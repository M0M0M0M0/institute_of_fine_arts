import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'app/router.dart';
import 'core/live.dart';
import 'core/push.dart';
import 'features/auth/auth.dart';
import 'features/notifications/notifications.dart';
import 'app/splash_screen.dart';
import 'app/theme.dart';
import 'app/wide_canvas.dart';
import 'shared/art_dialog.dart';

/// Entry point of the app. ProviderScope wraps everything so Riverpod can be used.
void main() {
  runApp(const ProviderScope(child: FineArtsApp()));
}

/// Root widget: go_router navigation by role, push notifications (core/push.dart) and live updates (core/live.dart).
class FineArtsApp extends ConsumerStatefulWidget {
  const FineArtsApp({super.key});

  @override
  ConsumerState<FineArtsApp> createState() => _FineArtsAppState();
}

class _FineArtsAppState extends ConsumerState<FineArtsApp> {
  /// Shows a push that arrives while the app is open.
  final _messenger = GlobalKey<ScaffoldMessengerState>();

  @override
  void initState() {
    super.initState();
    ref.read(pushProvider).start(onMessage: _showPush, onOpen: _openPush, explain: _explainPush);
    // Live updates: open screens reload themselves when their data changes on the server
    ref.read(liveProvider).start();
  }

  /// Says what the notifications are for before the phone asks for the permission; true = go on and ask.
  Future<bool> _explainPush() async {
    final context = ref.read(routerProvider).routerDelegate.navigatorKey.currentContext;
    if (context == null || !context.mounted) return false;
    final yes = await showDialog<bool>(
      context: context,
      builder: (context) => ArtDialog(
        title: const Text('Turn on notifications?'),
        content: const Text(
          'IFA can tell you when a competition opens, an entry is graded, results or awards are published, or a '
          'painting is invited to an exhibition.\n\n'
          'Your phone will ask you next. You can turn them off at any time in the phone settings; the bell in the '
          'app keeps every notification either way.',
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('NOT NOW')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('CONTINUE')),
        ],
      ),
    );
    return yes ?? false;
  }

  void _showPush(String title, String body, String? link) {
    _messenger.currentState?.showSnackBar(SnackBar(
      content: Text(body.isEmpty ? title : '$title: $body', maxLines: 3, overflow: TextOverflow.ellipsis),
      action: SnackBarAction(label: 'Open', onPressed: () => _openPush(link)),
    ));
  }

  /// A tapped push opens its screen, or the notification list when the app has no such screen.
  void _openPush(String? link) => openAppRoute(ref.read(routerProvider), appRouteFor(link) ?? '/notifications');

  @override
  Widget build(BuildContext context) {
    final router = ref.watch(routerProvider);
    // Signed in (login or restored session) → register this phone for push
    ref.listen(authControllerProvider, (prev, next) {
      final before = prev == null ? null : currentUserOf(prev)?.accountId;
      final now = currentUserOf(next)?.accountId;
      if (now != null && now != before) ref.read(pushProvider).signedIn();
      // Another account (or none): the live connection carries the new token
      if (now != before) ref.read(liveProvider).restart();
    });
    return MaterialApp.router(
      title: 'IFA',
      debugShowCheckedModeBanner: false,
      theme: buildTheme(),
      scaffoldMessengerKey: _messenger,
      routerConfig: router,
      // Animated splash over the first page (after the native splash), then fades away
      builder: (context, child) => WideCanvas(child: ArtSplashScreen(child: child ?? const SizedBox.shrink())),
    );
  }
}
