import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:fine_arts_mobile/app/router.dart';
import 'package:fine_arts_mobile/core/api_client.dart';
import 'package:fine_arts_mobile/main.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// Answers the app with the JSON of the real API: `test/fixtures/api.json` holds the answers the web gave for its sample
/// data on 22 Dec 2026, by role and address. Every date is moved so that "today" is today. What the app sends is kept in
/// [sent]; an address without an answer gives 404 and is kept in [missing].
class FakeServer implements HttpClientAdapter {
  static final DateTime _captured = DateTime.utc(2026, 12, 22);

  /// A picture of one pixel.
  static final Uint8List _picture = base64Decode(
      'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==');

  late final Map<String, dynamic> _answers = _load();

  /// What the app sent (not the GETs): "POST /api/…" → body.
  final List<(String, Object?)> sent = [];
  final Set<String> missing = {};

  /// Next answers of one address: "POST /api/…" → status and body.
  final Map<String, (int, Object?)> next = {};

  static Map<String, dynamic> _load() {
    final now = DateTime.now();
    final days = DateTime.utc(now.year, now.month, now.day).difference(_captured).inDays;
    final text = File('test/fixtures/api.json').readAsStringSync().replaceAllMapped(RegExp(r'"(20\d\d)-(\d\d)-(\d\d)'), (m) {
      final d = DateTime.utc(int.parse(m[1]!), int.parse(m[2]!), int.parse(m[3]!) + days);
      return '"${d.toIso8601String().substring(0, 10)}';
    });
    return jsonDecode(text) as Map<String, dynamic>;
  }

  /// The stored answer of an address, to read or change it in a test.
  dynamic answer(String role, String path) =>
      (_answers[role] as Map<String, dynamic>)[path] ?? (_answers['guest'] as Map<String, dynamic>)[path];

  void setAnswer(String role, String path, Object? body) => (_answers[role] as Map<String, dynamic>)[path] = body;

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(RequestOptions o, Stream<Uint8List>? body, Future<void>? cancel) async {
    final path = Uri.parse(o.path).path;
    final role = (o.headers['Authorization'] as String?)?.replaceFirst('Bearer ', '') ?? 'guest';
    final key = '${o.method} $path';
    if (o.method != 'GET') sent.add((key, o.data));
    if (next.remove(key) case final prepared?) return _json(prepared.$2, prepared.$1);

    if (path == '/api/auth/login') {
      final name = ((o.data as Map)['username'] as String).replaceAll(RegExp(r'\d'), '');
      if (_answers[name] == null) return _json({'title': 'Invalid username or password.', 'status': 401}, 401);
      return _json({'token': name, 'user': answer(name, '/api/auth/me')});
    }
    if (o.method == 'GET' && (path.endsWith('/image') || path.startsWith('/api/submission-images') || path.endsWith('/thumbnail'))) {
      return ResponseBody.fromBytes(_picture, 200, headers: {
        Headers.contentTypeHeader: ['image/png'],
      });
    }
    if (o.method == 'GET') {
      final found = answer(role, path);
      if (found == null) missing.add('$role $path');
      return found == null ? _json({'title': 'Not found.', 'status': 404}, 404) : _json(found);
    }
    // A change is answered with the record it changed, when there is one
    for (var p = path; p.lastIndexOf('/') > 4; p = p.substring(0, p.lastIndexOf('/'))) {
      if (answer(role, p) case final Map<String, dynamic> record) return _json(record);
    }
    return _json({});
  }

  static ResponseBody _json(Object? data, [int status = 200]) => ResponseBody.fromString(jsonEncode(data), status, headers: {
        Headers.contentTypeHeader: ['application/json'],
      });
}

/// The whole app on a phone, connected to a [FakeServer].
class AppUnderTest {
  AppUnderTest(this.tester, this.server);

  final WidgetTester tester;
  final FakeServer server;

  /// Starts the app as a guest, or signs in as "student", "staff" or "teacher" with the login screen.
  static Future<AppUnderTest> start(WidgetTester tester, {String? role, Size size = const Size(412, 915)}) async {
    SharedPreferences.setMockInitialValues({});
    FlutterSecureStorage.setMockInitialValues({});
    tester.view.physicalSize = size;
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final server = FakeServer();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        dioProvider.overrideWith((ref) {
          final storage = ref.watch(tokenStorageProvider);
          return Dio(BaseOptions(baseUrl: 'http://localhost'))
            ..httpClientAdapter = server
            ..interceptors.add(InterceptorsWrapper(onRequest: (o, handler) async {
              if (await storage.read() case final token?) o.headers['Authorization'] = 'Bearer $token';
              handler.next(o);
            }));
        }),
      ],
      child: const FineArtsApp(),
    ));
    final app = AppUnderTest(tester, server);
    await app.settle();
    if (role != null) {
      await app.go('/login');
      await tester.enterText(find.byType(TextField).at(0), '${role}01');
      await tester.enterText(find.byType(TextField).at(1), 'secret');
      await app.tap('SIGN IN');
    }
    return app;
  }

  GoRouter get router => ProviderScope.containerOf(tester.element(find.byType(FineArtsApp))).read(routerProvider);

  String get path => router.state.uri.toString();

  /// Lets requests, pictures and animations finish (some screens keep animating, so not pumpAndSettle).
  Future<void> settle() async {
    for (var i = 0; i < 12; i++) {
      await tester.pump(const Duration(milliseconds: 250));
    }
  }

  Future<void> go(String path) async {
    router.go(path);
    await settle();
  }

  Future<void> push(String path) async {
    router.push(path);
    await settle();
  }

  /// Taps a text, a button or an icon that may be further down the page.
  Future<void> tap(Object target) async {
    final finder = switch (target) {
      Finder f => f,
      IconData i => find.byIcon(i),
      _ => find.text('$target'),
    };
    // A message of the action before covers the buttons at the bottom
    if (find.byType(SnackBar).evaluate().isNotEmpty) await tester.pump(const Duration(seconds: 5));
    await settle();
    await reveal(finder);
    await tester.pump(const Duration(milliseconds: 300));
    await tester.tap(finder.last, warnIfMissed: false);
    await settle();
  }

  /// Scrolls down to something further down the page (lists only build what is near the screen).
  Future<void> reveal(Finder finder) async {
    for (var i = 0; i < 15 && finder.evaluate().isEmpty; i++) {
      await tester.drag(find.byType(Scrollable).hitTestable().first, const Offset(0, -300), warnIfMissed: false);
      await tester.pump(const Duration(milliseconds: 300));
    }
    expect(finder, findsWidgets, reason: 'on $path');
    await tester.ensureVisible(finder.last);
  }

  /// Types in the field with this label.
  Future<void> type(String label, String text) async {
    final field = find.ancestor(of: find.text(label), matching: find.byType(TextField));
    await reveal(field);
    await tester.enterText(field.last, text);
    await tester.pump();
  }

  /// The body of the last change sent to an address.
  Object? body(String key) => server.sent.lastWhere((s) => s.$1 == key, orElse: () => fail('$key was not sent: ${server.sent}')).$2;

  /// Snack bars and pages: the text is on the screen.
  void shows(String text) => expect(find.textContaining(text), findsWidgets, reason: path);
}
