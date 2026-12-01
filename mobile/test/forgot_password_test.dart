import 'package:fine_arts_mobile/app/theme.dart';
import 'package:fine_arts_mobile/core/api_client.dart';
import 'package:fine_arts_mobile/core/token_storage.dart';
import 'package:fine_arts_mobile/features/auth/auth.dart';
import 'package:fine_arts_mobile/features/auth/forgot_password_screen.dart';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _Repo extends AuthRepository {
  _Repo({this.fail = false}) : super(Dio(), TokenStorage());

  final bool fail;
  String? asked;

  @override
  Future<String> forgotPassword(String userNameOrEmail) async {
    asked = userNameOrEmail;
    if (fail) throw ApiException('Too many attempts.', statusCode: 429);
    return 'If the account exists, an e-mail is on its way.';
  }
}

Future<void> _pump(WidgetTester tester, _Repo repo) => tester.pumpWidget(ProviderScope(
      overrides: [authRepositoryProvider.overrideWithValue(repo)],
      child: MaterialApp(theme: buildTheme(), home: const ForgotPasswordScreen()),
    ));

void main() {
  testWidgets('the request is checked, sent and answered with the same text for everyone', (tester) async {
    final repo = _Repo();
    await _pump(tester, repo);
    await tester.tap(find.text('SEND THE LINK'));
    await tester.pump();
    expect(find.text('Enter your username or e-mail'), findsOneWidget);
    expect(repo.asked, isNull);

    await tester.enterText(find.byType(TextFormField), ' student01 ');
    await tester.tap(find.text('SEND THE LINK'));
    await tester.pumpAndSettle();
    expect(repo.asked, 'student01');
    expect(find.text('If the account exists, an e-mail is on its way.'), findsOneWidget);
    expect(find.text('SEND THE LINK'), findsNothing);
  });

  testWidgets('a refused request shows why and can be tried again', (tester) async {
    await _pump(tester, _Repo(fail: true));
    await tester.enterText(find.byType(TextFormField), 'student01');
    await tester.tap(find.text('SEND THE LINK'));
    await tester.pumpAndSettle();
    expect(find.text('Too many attempts.'), findsOneWidget);
    expect(find.text('SEND THE LINK'), findsOneWidget);
  });
}
