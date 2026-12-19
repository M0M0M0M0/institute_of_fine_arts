import 'dart:async';
import 'dart:io' show Platform;

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:signalr_netcore/signalr_client.dart';

import '../features/awarding/awarding.dart';
import '../features/competitions/competitions.dart';
import '../features/exhibitions/exhibitions.dart';
import '../features/gallery/gallery.dart';
import '../features/grading/grading.dart';
import '../features/notifications/notifications.dart';
import '../features/staff/dashboard.dart';
import '../features/student/dashboard.dart';
import '../features/submissions/submissions.dart';
import 'config.dart';
import 'api_client.dart';

/// Live updates (SignalR hub `/hubs/live` of the server, see Infrastructure/Live there).
///
/// The server sends `changed` with the topics that changed ("competitions", "competition:12", "submission:345",
/// "exhibition:3", "clock" when a new day began, "notifications" for this account…), never the data. The app
/// turns them into [LiveArea]s and invalidates the providers of those areas: a screen that watches one of them loads
/// itself again through the API (same permission checks as always) and keeps showing its content meanwhile; providers
/// no screen watches are not loaded. Several signals in a row give one refresh.
///
/// The connection is opened at start (guests too) and again after signing in or out (the token goes as
/// `access_token`). Coming back to the app, or reconnecting after the network was lost, refreshes every area, since
/// signals may have been missed meanwhile.
enum LiveArea { competitions, submissions, exhibitions, notifications }

/// The areas a list of topics concerns.
Set<LiveArea> liveAreasFor(Iterable<String> topics) {
  final areas = <LiveArea>{};
  for (final t in topics) {
    if (t == 'clock') {
      // Statuses calculated from the dates (open / closed / exhibition running) change at midnight
      areas
        ..add(LiveArea.competitions)
        ..add(LiveArea.exhibitions);
    } else if (t == 'competitions' || t.startsWith('competition:')) {
      areas.add(LiveArea.competitions);
    } else if (t.startsWith('submission:')) {
      areas.add(LiveArea.submissions);
    } else if (t == 'exhibitions' || t.startsWith('exhibition:') || t.startsWith('entry:') || t.startsWith('invitation:')) {
      areas.add(LiveArea.exhibitions);
    } else if (t == 'notifications') {
      areas.add(LiveArea.notifications);
    }
  }
  return areas;
}

class LiveController {
  LiveController(this._ref);

  final Ref _ref;
  HubConnection? _connection;
  Timer? _retry;
  Timer? _debounce;
  final _pending = <LiveArea>{};
  AppLifecycleListener? _lifecycle;
  bool _started = false;

  /// Delay before retrying a connection that could not be opened.
  Duration _retryDelay = const Duration(seconds: 5);

  /// Widget tests and the web build of the app do not connect.
  static bool get _enabled => !kIsWeb && !Platform.environment.containsKey('FLUTTER_TEST');

  /// Opens the connection and follows the app's life cycle. Never throws.
  void start() {
    if (_started || !_enabled) return;
    _started = true;
    _lifecycle = AppLifecycleListener(onResume: _resumed);
    _connect();
  }

  /// Signed in or out: connect again with the new token (or none).
  Future<void> restart() async {
    if (!_started) return;
    await _disconnect();
    _connect();
  }

  void _resumed() {
    _refresh(LiveArea.values.toSet());
    if (_connection?.state != HubConnectionState.Connected) restart();
  }

  void _connect() {
    _retry?.cancel();
    final tokens = _ref.read(tokenStorageProvider);
    final connection = HubConnectionBuilder()
        .withUrl(
          '$apiBaseUrl/hubs/live',
          options: HttpConnectionOptions(accessTokenFactory: () async => await tokens.read() ?? ''),
        )
        .withAutomaticReconnect()
        .build();
    connection.on('changed', (arguments) {
      final topics = (arguments?.firstOrNull as List?)?.whereType<String>() ?? const <String>[];
      _refresh(liveAreasFor(topics));
    });
    // Back after losing the network: signals may have been missed
    connection.onreconnected(({connectionId}) => _refresh(LiveArea.values.toSet()));
    // Reconnecting gave up: keep trying in the background
    connection.onclose(({error}) {
      if (identical(_connection, connection)) _scheduleRetry();
    });
    _connection = connection;
    connection.start()?.then((_) {
      _retryDelay = const Duration(seconds: 5);
    }).catchError((Object e) {
      debugPrint('Live updates: could not connect ($e)');
      if (identical(_connection, connection)) _scheduleRetry();
    });
  }

  void _scheduleRetry() {
    _retry?.cancel();
    _retry = Timer(_retryDelay, _connect);
    // Wait a little longer each time, at most a minute
    final next = _retryDelay * 2;
    _retryDelay = next > const Duration(minutes: 1) ? const Duration(minutes: 1) : next;
  }

  Future<void> _disconnect() async {
    _retry?.cancel();
    final connection = _connection;
    _connection = null;
    try {
      await connection?.stop();
    } catch (_) {}
  }

  void _refresh(Set<LiveArea> areas) {
    if (areas.isEmpty) return;
    _pending.addAll(areas);
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 500), () {
      final now = Set<LiveArea>.of(_pending);
      _pending.clear();
      for (final area in now) {
        _invalidate(area);
      }
    });
  }

  void _invalidate(LiveArea area) {
    final ref = _ref;
    switch (area) {
      case LiveArea.competitions:
        ref.invalidate(homeProvider);
        ref.invalidate(competitionListProvider);
        ref.invalidate(competitionDetailProvider);
        ref.invalidate(competitionAwardsProvider);
        ref.invalidate(mySubmissionIdProvider);
        ref.invalidate(galleryPreviewProvider);
        // Publishing the results changes the entries and their pages too
        ref.invalidate(mySubmissionsProvider);
        ref.invalidate(allMySubmissionsProvider);
        ref.invalidate(submissionDetailProvider);
        ref.invalidate(gradingCompetitionsProvider);
        ref.invalidate(gradingListProvider);
        ref.invalidate(awardingCompetitionsProvider);
        ref.invalidate(awardingDetailProvider);
        ref.invalidate(awardCandidatesProvider);
        ref.invalidate(resultAdjustedAtProvider);
        ref.invalidate(studentDashboardProvider);
        ref.invalidate(staffDashboardProvider);
      case LiveArea.submissions:
        ref.invalidate(mySubmissionsProvider);
        ref.invalidate(allMySubmissionsProvider);
        ref.invalidate(submissionDetailProvider);
        ref.invalidate(gradingListProvider);
        ref.invalidate(gradingDetailProvider);
        ref.invalidate(awardingDetailProvider);
        ref.invalidate(awardCandidatesProvider);
        ref.invalidate(studentEligibleProvider);
        ref.invalidate(studentDashboardProvider);
        ref.invalidate(staffDashboardProvider);
      case LiveArea.exhibitions:
        resetExhibitionData(ref);
        ref.invalidate(studentDashboardProvider);
        ref.invalidate(staffDashboardProvider);
      case LiveArea.notifications:
        ref.invalidate(unreadCountProvider);
        ref.invalidate(notificationListProvider);
    }
  }

  void dispose() {
    _debounce?.cancel();
    _lifecycle?.dispose();
    _disconnect();
  }
}

final liveProvider = Provider<LiveController>((ref) {
  final controller = LiveController(ref);
  ref.onDispose(controller.dispose);
  return controller;
});
