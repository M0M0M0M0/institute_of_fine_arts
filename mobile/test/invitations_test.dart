import 'package:fine_arts_mobile/app/theme.dart';
import 'package:fine_arts_mobile/features/exhibitions/exhibitions.dart';
import 'package:fine_arts_mobile/features/exhibitions/invitation_screens.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Map<String, dynamic> _json({String state = 'OPEN', int? entryId}) => {
      'id': 3,
      'exhibitionId': 2,
      'exhibitionName': 'Saigon Spring',
      'venue': 'Museum',
      'city': 'Saigon',
      'startDate': '2026-12-21',
      'endDate': '2026-12-28',
      'submissionId': 11,
      'title': 'Morning Mist',
      'hasThumbnail': false,
      'competitionTitle': 'Hometown Landscapes',
      'studentName': 'Le Hoang Phuc',
      'studentCode': 'HV0003',
      'message': 'Please tell us your price.',
      'respondBy': '2026-12-11',
      'declineReason': null,
      'entryId': entryId,
      'askingPrice': entryId == null ? null : 200.0,
      'state': state,
    };

Future<void> _pump(WidgetTester tester, Widget child, Map<String, dynamic> json) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      myInvitationProvider.overrideWith((ref, id) async => Invitation.fromJson(json)),
      exhibitionInvitationsProvider.overrideWith((ref, id) async => [Invitation.fromJson(json)]),
    ],
    child: MaterialApp(theme: buildTheme(), home: child),
  ));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('an open invitation can be answered; the price is checked', (tester) async {
    await _pump(tester, const InvitationDetailScreen(id: 3), _json());
    expect(find.text('Morning Mist'), findsOneWidget);
    expect(find.text('Please tell us your price.'), findsOneWidget);
    await tester.tap(find.text('Agree'));
    await tester.pump();
    expect(find.text('Please enter an asking price greater than 0'), findsOneWidget);
    expect(find.text('Decline'), findsOneWidget);
  });

  testWidgets('an answered or expired invitation is read only', (tester) async {
    await _pump(tester, const InvitationDetailScreen(id: 3), _json(state: 'EXPIRED'));
    expect(find.text('Expired'), findsOneWidget);
    expect(find.text('Agree'), findsNothing);
    expect(find.text('Decline'), findsNothing);
  });

  testWidgets('staff see the invitations of an exhibition and withdraw open ones', (tester) async {
    Invitation? withdrawn;
    await _pump(tester, Scaffold(body: ExhibitionInvitations(exhibitionId: 2, onWithdraw: (i) => withdrawn = i)), _json());
    expect(find.textContaining('Waiting for an answer by 11 Dec 2026'), findsOneWidget);
    await tester.tap(find.text('Withdraw'));
    expect(withdrawn?.id, 3);
  });
}
