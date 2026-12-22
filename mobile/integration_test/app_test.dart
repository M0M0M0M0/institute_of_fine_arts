import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:fine_arts_mobile/app/router.dart';
import 'package:fine_arts_mobile/core/api_client.dart';
import 'package:fine_arts_mobile/features/submissions/photo_camera.dart';
import 'package:fine_arts_mobile/main.dart';
import 'package:flutter/material.dart';
import 'package:flutter_quill/flutter_quill.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

/// Works the app on a phone by itself, against a running server with the sample data. The entry it submits is deleted at the end.
///
///   flutter test integration_test --dart-define=API_BASE_URL=http://192.168.1.10:5000
///   (the phone is connected and shows its home screen; push permission: answered "Not now")
const _username = String.fromEnvironment('TEST_USER', defaultValue: 'student01');
const _password = String.fromEnvironment('TEST_PASSWORD', defaultValue: 'Student@123');

/// A small JPEG (a light square on grey).
const _photo =
  '/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDACgcHiMeGSgjISMtKygwPGRBPDc3PHtYXUlkkYCZlo+AjIqgtObDoKrarYqMyP/L2u71////m8H///'
  '/6/+b9//j/wAALCADIAPABAREA/8QAFQABAQAAAAAAAAAAAAAAAAAAAAT/xAAYEAEAAwEAAAAAAAAAAAAAAAAABUOBwf/aAAgBAQAAPwCcAAAA'
  'AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAA'
  'BZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z'
  '1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAAAI5CveIwAAABZH2Z1YAAA'
  'AI5CveIwAAABZH2Z1YAAAAI5CveIwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAH/2Q==';

/// Stands in for the camera app, which a test cannot press.
class _Camera extends PhotoCamera {
  @override
  bool get available => true;

  @override
  Future<Uint8List?> take(String form) async => base64Decode(_photo);
}

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();
  studentStory();
}

void studentStory() {
  testWidgets('a student signs in, submits an entry, sees the results, signs out', (tester) async {
    /// Waits for something to appear, at most 20 seconds (the network is real).
    Future<void> waitFor(Finder finder) async {
      for (var i = 0; i < 100 && finder.evaluate().isEmpty; i++) {
        await tester.pump(const Duration(milliseconds: 200));
      }
      expect(finder, findsWidgets);
      await tester.pump(const Duration(milliseconds: 500));
    }

    Future<void> tap(Finder finder) async {
      for (var i = 0; i < 30 && finder.evaluate().isEmpty; i++) {
        final page = find.byType(Scrollable).hitTestable();
        if (page.evaluate().isNotEmpty) await tester.drag(page.first, const Offset(0, -250), warnIfMissed: false);
        await tester.pump(const Duration(milliseconds: 300));
      }
      await tester.ensureVisible(finder.last);
      await tester.pump(const Duration(milliseconds: 500));
      await tester.tap(finder.last);
      await tester.pump(const Duration(milliseconds: 800));
    }

    await tester.pumpWidget(ProviderScope(
      overrides: [photoCameraProvider.overrideWithValue(_Camera())],
      child: const FineArtsApp(),
    ));
    await tester.pump(const Duration(seconds: 4)); // splash screen
    final container = ProviderScope.containerOf(tester.element(find.byType(FineArtsApp)));
    final router = container.read(routerProvider);

    // Sign in
    router.go('/login');
    await waitFor(find.text('SIGN IN'));
    await tester.enterText(find.byType(TextField).at(0), _username);
    await tester.enterText(find.byType(TextField).at(1), _password);
    await tap(find.text('SIGN IN'));
    await waitFor(find.byType(NavigationBar));
    if (find.text('NOT NOW').evaluate().isNotEmpty) await tap(find.text('NOT NOW'));

    // An open competition the student has not entered yet
    final dio = container.read(dioProvider);
    final entered = {
      for (final s in (await dio.get<List<dynamic>>('/api/my/submissions')).data!) (s as Map)['competitionId'],
    };
    final open = (await dio.get<List<dynamic>>('/api/competitions')).data!
        .cast<Map<String, dynamic>>()
        .where((c) => c['status'] == 'ONGOING' && !entered.contains(c['id']))
        .firstOrNull;
    expect(open, isNotNull, reason: '$_username has already entered every open competition');

    // Submit
    router.push('/student/submissions/new?competitionId=${open!['id']}');
    await waitFor(find.text('Take a photo'));
    await tap(find.text('Take a photo'));
    await tester.enterText(find.widgetWithText(TextFormField, 'Title *'), 'Automatic test');
    // Description, then the poem: the next rich text box that is still empty
    final emptyBox = find.byWidgetPredicate((w) => w is QuillEditor && w.controller.document.toPlainText().trim().isEmpty);
    for (final text in ['Painted by the test', 'Two lines of a poem']) {
      for (var i = 0; i < 10 && emptyBox.evaluate().isEmpty; i++) {
        await tester.drag(find.byType(Scrollable).hitTestable().first, const Offset(0, -250), warnIfMissed: false);
        await tester.pump(const Duration(milliseconds: 300));
      }
      tester.widget<QuillEditor>(emptyBox.first).controller.document.insert(0, text);
      await tester.pump(const Duration(milliseconds: 300));
    }
    final submit = find.ancestor(of: find.text('Submit entry'), matching: find.bySubtype<FilledButton>());
    await tap(submit);
    for (var i = 0; i < 100 && submit.evaluate().isNotEmpty; i++) {
      await tester.pump(const Duration(milliseconds: 200)); // sending the picture
    }
    expect(submit, findsNothing, reason: 'the form is still open');
    final mine = (await dio.get<List<dynamic>>('/api/my/submissions')).data!.cast<Map<String, dynamic>>();
    final entry = mine.firstWhere((s) => s['title'] == 'Automatic test');

    // The result of an older entry: rating and scores
    final graded = mine.where((s) => s['rating'] != null).firstOrNull;
    if (graded != null) {
      router.push('/student/submissions/${graded['id']}');
      await waitFor(find.text(graded['title'] as String));
      for (var i = 0; i < 15 && find.text('Rating').evaluate().isEmpty; i++) {
        await tester.drag(find.byType(Scrollable).hitTestable().first, const Offset(0, -250), warnIfMissed: false);
        await tester.pump(const Duration(milliseconds: 300));
      }
      expect(find.text('Rating'), findsWidgets);
    }

    // Leave everything as it was
    final deleted = await dio.delete<void>('/api/submissions/${entry['id']}', options: Options(validateStatus: (_) => true));
    expect(deleted.statusCode, 204);
    router.go('/student/account');
    await waitFor(find.textContaining(RegExp('sign out', caseSensitive: false)));
    await tester.pump(const Duration(seconds: 5)); // the last message covers the button
    await tap(find.textContaining(RegExp('sign out', caseSensitive: false)));
    for (var i = 0; i < 50 && router.state.uri.path.startsWith('/student'); i++) {
      await tester.pump(const Duration(milliseconds: 200));
    }
    expect(router.state.uri.path, isNot(startsWith('/student')));
  });
}
