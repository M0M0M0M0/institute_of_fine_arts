import 'package:flutter/material.dart';
import 'package:flutter_quill/flutter_quill.dart';
import 'package:flutter_test/flutter_test.dart';

import 'support/fake_server.dart';

/// The whole app from the login screen on, with the real answers of the API (support/fake_server.dart).
void main() {
  /// Every screen a role can reach, with the text that proves its data is shown.
  const screens = {
    'guest': {
      '/': 'Wildlife', '/competitions': 'Colors of Autumn', '/competitions/1': 'Hometown Landscapes', '/competitions/4': 'Colors of Autumn',
      '/gallery': 'The Old Bison', '/gallery/artworks/10': 'The Old Bison', '/privacy': 'Privacy', '/forgot-password': 'Forgot',
    },
    'student': {
      '/student': 'Phuc', '/student/competitions': 'Colors of Autumn', '/student/entries': 'Harvest Moon',
      '/student/exhibitions': 'Winter Light', '/student/account': 'HV0003', '/notifications': 'Notifications', '/competitions/2': 'Wildlife',
      '/student/submissions/3': 'Morning Mist', '/student/submissions/17': 'Last Bus Home', '/student/submissions/21': 'Harvest Moon',
      '/student/submissions/21/edit': 'Cover', '/student/submissions/new?competitionId=4': 'Accompanying text',
      '/student/exhibitions/1': 'Young Artists', '/student/exhibitions/3': 'Open Air', '/student/exhibitions/4': 'Winter Light',
      '/student/exhibitions/4/propose': 'Choose an entry', '/student/exhibition-entries/4': 'Unsold', '/student/exhibition-entries/7': 'Kingfisher',
      '/student/exhibition-entries/9': 'Withdrawn', '/student/exhibition-entries/11': 'Waiting for the staff', '/student/exhibition-offers': 'Kingfisher',
      '/student/invitations/1': 'Saigon', '/student/invitations/2': 'River Colours',
    },
    'staff': {
      '/staff': 'Mai', '/staff/grading': 'Wildlife', '/staff/awarding': 'Wildlife', '/staff/exhibitions': 'Winter Light', '/staff/account': 'NV0006',
      '/staff/competitions/1/submissions': 'Morning Mist', '/staff/submissions/1/evaluate': 'Jury', '/staff/awarding/1': 'First Prize',
      '/staff/awarding/3': 'City at Night', '/staff/exhibitions/1': 'Young Artists', '/staff/exhibitions/2': 'Saigon', '/staff/exhibitions/3': 'Cancelled',
      '/staff/exhibitions/2/edit': 'Save', '/staff/exhibitions/4/pool': 'No painting in the pool', '/staff/exhibitions/4/invite': 'Winter Light',
      '/staff/exhibition-entries/1': 'Not paid yet', '/staff/exhibition-entries/2': 'Paid on', '/staff/exhibition-entries/5': 'Unsold',
    },
    'teacher': {
      '/teacher': 'City at Night', '/teacher/account': 'NV0003', '/teacher/competitions/3/submissions': 'Last Bus Home',
      '/teacher/submissions/17/evaluate': 'Last Bus Home', '/teacher/submissions/1/evaluate': 'Jury',
    },
  };

  screens.forEach((role, pages) {
    testWidgets('$role: every screen opens and shows the data of the API', (tester) async {
      final app = await AppUnderTest.start(tester, role: role == 'guest' ? null : role);
      final problems = <String>[];
      for (final MapEntry(key: path, value: text) in pages.entries) {
        await app.go(path);
        final error = tester.takeException();
        if (error != null) problems.add('$path: $error');
        final shown = find.textContaining(RegExp(RegExp.escape(text), caseSensitive: false), findRichText: true);
        for (var i = 0; i < 12 && shown.evaluate().isEmpty; i++) {
          await tester.drag(find.byType(Scrollable).hitTestable().last, const Offset(0, -300), warnIfMissed: false);
          await tester.pump(const Duration(milliseconds: 300));
        }
        if (shown.evaluate().isEmpty) problems.add('$path: "$text" is not shown, now at ${app.path}');
      }
      expect(problems, isEmpty);
      expect(app.server.missing, isEmpty);
    });
  });

  testWidgets('signing in: a wrong name is refused, sign out goes back to the public pages', (tester) async {
    final app = await AppUnderTest.start(tester, role: 'nobody');
    app.shows('Invalid username or password.');

    await tester.enterText(find.byType(TextField).at(0), 'student03');
    await app.tap('SIGN IN');
    expect(app.path, '/student');
    await app.go('/student/account');
    await app.tap(find.textContaining(RegExp('sign out', caseSensitive: false)));
    if (find.byType(Dialog).evaluate().isNotEmpty) await app.tap(find.textContaining(RegExp('sign out', caseSensitive: false)));
    expect(app.path, isNot(startsWith('/student')));
  });

  group('student and exhibitions', () {
    testWidgets('proposes a painting: entry and price are required', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'student');
      app.server.next['POST /api/student/exhibition-entries'] = (201, app.server.answer('student', '/api/student/exhibition-entries/11'));
      await app.push('/student/exhibitions/4/propose');
      await app.tap('Send proposal');
      app.shows('Please choose the entry');
      await app.tap('Kingfisher');
      await app.tap('Send proposal');
      app.shows('Please enter an asking price');
      await app.type('Asking price', '1,250.50');
      await app.tap('Send proposal');

      expect(app.body('POST /api/student/exhibition-entries'), containsPair('askingPrice', 1250.5));
      expect(app.path, '/student/exhibition-entries/11');
    });

    testWidgets('changes the price of a waiting proposal, then withdraws it', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'student');
      await app.go('/student/exhibitions');
      await app.push('/student/exhibition-entries/11');
      await app.type('Asking price', '0');
      await app.tap('Save price');
      app.shows('Please enter an asking price greater than 0');
      await app.type('Asking price', '175');
      await app.tap('Save price');
      expect(app.body('PUT /api/student/exhibition-entries/11'), allOf(containsPair('askingPrice', 175), contains('rowVersion')));

      await app.tap(find.widgetWithText(OutlinedButton, 'Withdraw'));
      await app.tap('KEEP IT');
      expect(app.server.sent.where((s) => s.$1.startsWith('DELETE')), isEmpty);
      await app.tap(find.widgetWithText(OutlinedButton, 'Withdraw'));
      await app.tap('WITHDRAW');
      app.body('DELETE /api/student/exhibition-entries/11');
      expect(app.path, '/student/exhibitions');
    });

    testWidgets('a change made by the staff meanwhile is told (409)', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'student');
      app.server.next['PUT /api/student/exhibition-entries/11'] = (409, {'title': 'The staff has just reviewed this proposal.', 'status': 409});
      await app.push('/student/exhibition-entries/11');
      await app.tap('Save price');
      app.shows('The staff has just reviewed this proposal.');
    });

    testWidgets('answers an invitation', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'student');
      await app.push('/student/invitations/2');
      await app.type('Your asking price', '');
      await app.tap('Agree');
      app.shows('Please enter an asking price');
      app.server.next['POST /api/student/invitations/2/accept'] = (200, {'entryId': 7});
      await app.type('Your asking price', '220');
      await app.tap('Agree');
      expect(app.body('POST /api/student/invitations/2/accept'), containsPair('askingPrice', 220));
      expect(app.path, '/student/exhibition-entries/7');

      await app.push('/student/invitations/2');
      await app.tap('Decline');
      await app.type('Reason (optional)', 'I sold it');
      await app.tap('DECLINE');
      expect(app.body('POST /api/student/invitations/2/decline'), {'reason': 'I sold it'});
    });

    testWidgets('offers a painting to the institute (BR-55): for sale needs a price', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'student');
      await app.go('/student/exhibitions');
      await app.tap('Exhibition offers');
      await app.tap('Kingfisher');
      await app.tap(find.byWidgetPredicate((w) => w is RadioListTile).last);
      await app.tap('SAVE');
      app.shows('Please enter an asking price');
      await app.type('Asking price', '300');
      await app.tap('SAVE');
      expect(app.server.sent.last.$1, 'PUT /api/student/exhibition-offers/11');
      app.shows('Your choice has been saved.');
    });
  });

  group('staff and exhibitions', () {
    testWidgets('reviews a proposal', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      await app.push('/staff/exhibition-entries/11');
      await app.tap('Reject');
      await app.tap('CONFIRM');
      app.shows('Please enter a reason');
      await app.type('Reason for rejecting *', 'Too large');
      await app.tap('CONFIRM');
      expect(app.body('POST /api/staff/exhibition-entries/11/review'), containsPair('reason', 'Too large'));
      await app.tap('Accept');
      expect(app.body('POST /api/staff/exhibition-entries/11/review'), containsPair('decision', 'Accepted'));
      app.shows('Proposal accepted.');
    });

    testWidgets('records a late sale to a new customer', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      await app.push('/staff/exhibition-entries/5');
      await app.tap('Record late sale');
      await app.type('Sold price *', '');
      await app.tap('SAVE');
      app.shows('Please enter a sold price');
      await app.type('Sold price *', '180');
      await app.tap('SAVE');
      app.shows('Please choose the buyer');
      await app.tap(find.byType(DropdownButtonFormField<int>));
      await app.tap('+ New customer');
      await app.tap('SAVE');
      app.shows('Please enter the new customer name');
      await app.type('Customer full name *', 'Ngo Van Mua');
      await app.tap('SAVE');
      final body = app.body('POST /api/staff/exhibition-entries/5/sell')! as Map;
      expect(body['soldPrice'], 180);
      expect((body['newCustomer'] as Map)['fullName'], 'Ngo Van Mua');
    });

    testWidgets('pays the student the whole price', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      final price = (app.server.answer('staff', '/api/staff/exhibition-entries/1') as Map)['soldPrice'] as num;
      await app.push('/staff/exhibition-entries/1');
      await app.tap('Record payout');
      await app.type('Amount paid *', '1');
      await app.tap('Record');
      app.shows('must equal the sold price');
      await app.type('Amount paid *', '$price');
      await app.tap('Record');
      expect(app.body('POST /api/staff/exhibition-entries/1/pay'), containsPair('paidAmount', price));
    });

    testWidgets('creates an exhibition: every field is checked', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      app.server.next['POST /api/staff/exhibitions'] = (201, app.server.answer('staff', '/api/staff/exhibitions/4'));
      await app.go('/staff/exhibitions');
      await app.tap('NEW');
      for (final (label, message, value) in [
        ('Exhibition name *', 'enter the exhibition name', 'Winter Light'),
        ('Venue *', 'enter the venue', 'Lotus Hall'),
        ('City (in Vietnam) *', 'enter the city', 'Hue'),
      ]) {
        await app.tap('Save');
        app.shows(message);
        await app.type(label, value);
      }
      await app.tap('Save');
      app.shows('choose the start and end dates');
      for (final label in ['Start date *', 'End date *']) {
        await app.tap(label);
        await app.tap('OK');
      }
      await app.tap('Save');
      expect(app.body('POST /api/staff/exhibitions'), containsPair('venue', 'Lotus Hall'));
      expect(app.path, '/staff/exhibitions/4');
    });

    testWidgets('edits, cancels with a reason and deletes', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      await app.go('/staff/exhibitions');
      await app.push('/staff/exhibitions/5');
      await app.tap('Edit');
      await app.type('City (in Vietnam) *', 'Da Lat');
      await app.tap('Save');
      expect(app.body('PUT /api/staff/exhibitions/5'), allOf(containsPair('city', 'Da Lat'), contains('rowVersion')));

      await app.tap('Cancel exhibition');
      await app.type('Reason for cancelling *', 'Flood');
      await app.tap('CONFIRM');
      expect(app.body('POST /api/staff/exhibitions/5/cancel'), {'reason': 'Flood'});
      await app.tap('Delete');
      await app.tap('DELETE');
      app.body('DELETE /api/staff/exhibitions/5');
      expect(app.path, '/staff/exhibitions');
    });

    testWidgets('invites students and withdraws an invitation', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      app.server.next['POST /api/staff/exhibitions/5/invitations'] = (200, {'invited': 1});
      await app.push('/staff/exhibitions/5');
      await app.tap('Invite students');
      await app.tap('Send invitations');
      app.shows('Please choose at least one painting');
      await app.tap(find.byType(CheckboxListTile).first);
      await app.type('Message to the students (optional)', 'Please join');
      await app.tap('Send 1 invitation');
      expect(app.body('POST /api/staff/exhibitions/5/invitations'), containsPair('message', 'Please join'));

      await app.tap(find.widgetWithText(TextButton, 'Withdraw').first);
      if (find.byType(Dialog).evaluate().isNotEmpty) await app.tap(find.byType(FilledButton).last);
      expect(app.server.sent.last.$1, contains('/withdraw'));
    });

    testWidgets('adds a painting of the pool', (tester) async {
      final app = await AppUnderTest.start(tester, role: 'staff');
      app.server.setAnswer('staff', '/api/staff/exhibitions/4/pool', {
        'items': [
          {
            'id': 9, 'title': 'Fox at Dusk', 'studentName': 'Nguyen Minh Khoa', 'studentCode': 'HV0001', 'competitionTitle': 'Wildlife',
            'rating': 'BEST', 'score': 91.25, 'hasThumbnail': true, 'offer': 'SALE', 'offerPrice': 180,
          },
        ],
        'page': 1, 'totalPages': 2, 'totalCount': 21,
      });
      app.server.next['POST /api/staff/exhibitions/4/pool'] = (200, {'added': 1});
      await app.push('/staff/exhibitions/4');
      await app.tap('Add from the pool');
      app.shows('91.25');
      await app.tap(Icons.chevron_right);
      await app.tap('Fox at Dusk');
      await app.tap('Add 1 to the exhibition');
      app.shows('1 painting added to the exhibition.');
      expect(app.body('POST /api/staff/exhibitions/4/pool'), {'submissionIds': [9]});
    });
  });

  testWidgets('staff revoke an award of published results, with a reason', (tester) async {
    final app = await AppUnderTest.start(tester, role: 'staff');
    await app.push('/staff/awarding/1');
    await app.tap(find.byTooltip('Award actions'));
    await app.tap('Revoke award');
    await app.tap('CONFIRM');
    expect(app.server.sent.where((s) => s.$1.contains('awarding')), isEmpty);
    await tester.enterText(find.byType(TextField).last, 'Copied work');
    await app.tap('CONFIRM');
    expect(app.server.sent.last.$1, contains('/api/staff/awarding'));
    expect(app.server.sent.last.$2, containsPair('reason', 'Copied work'));
  });

  testWidgets('a teacher grades an entry: every score is required, from 0 to 100', (tester) async {
    // A tall screen, so the whole form is there at once
    final app = await AppUnderTest.start(tester, role: 'teacher', size: const Size(412, 2600));
    await app.push('/teacher/submissions/17/evaluate');
    Future<void> score(int i, String value) async {
      await app.reveal(find.widgetWithText(TextFormField, 'Score *'));
      final field = find.widgetWithText(TextFormField, 'Score *').at(i);
      await tester.ensureVisible(field);
      await tester.enterText(field, value);
    }

    await score(0, '90');
    await score(1, '101');
    await app.tap('SAVE');
    expect(app.server.sent.where((s) => s.$1.contains('evaluation')), isEmpty);
    await score(1, '80');
    await score(2, '70');
    await app.tap('SAVE');
    app.shows('Please enter the strengths');
    tester.widget<QuillEditor>(find.byType(QuillEditor).first).controller.document.insert(0, 'Lovely light');
    await app.tap('SAVE');
    final body = app.body('PUT /api/staff/submissions/17/evaluation')! as Map;
    expect((body['scores'] as List).map((s) => (s as Map)['score']), [90, 80, 70]);
    expect(body['positivePoints'], contains('Lovely light'));
  });

  testWidgets('a student deletes an open entry after a question', (tester) async {
    final app = await AppUnderTest.start(tester, role: 'student');
    await app.go('/student/entries');
    await app.push('/student/submissions/21');
    await app.tap('Delete');
    await app.tap('CANCEL');
    expect(app.server.sent.where((s) => s.$1.startsWith('DELETE')), isEmpty);
    await app.tap('Delete');
    await app.tap('DELETE');
    app.body('DELETE /api/submissions/21');
  });
}
