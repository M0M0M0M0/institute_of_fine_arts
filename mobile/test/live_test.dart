import 'package:fine_arts_mobile/core/live.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('liveAreasFor', () {
    test('competition topics refresh the competition screens', () {
      expect(liveAreasFor(['competitions']), {LiveArea.competitions});
      expect(liveAreasFor(['competition:12']), {LiveArea.competitions});
    });

    test('an entry that was graded refreshes the entry screens', () {
      expect(liveAreasFor(['submission:345']), {LiveArea.submissions});
    });

    test('exhibitions, their entries and invitations refresh the exhibition screens', () {
      for (final t in ['exhibitions', 'exhibition:3', 'entry:7', 'invitation:9']) {
        expect(liveAreasFor([t]), {LiveArea.exhibitions}, reason: t);
      }
    });

    test('a new day refreshes everything calculated from the dates', () {
      expect(liveAreasFor(['clock']), {LiveArea.competitions, LiveArea.exhibitions});
    });

    test('several topics of one save give their areas once; unknown topics are ignored', () {
      expect(
        liveAreasFor(['submission:1', 'competition:2', 'competitions', 'notifications', 'something-new']),
        {LiveArea.submissions, LiveArea.competitions, LiveArea.notifications},
      );
      expect(liveAreasFor(const []), isEmpty);
    });
  });
}
