import 'package:fine_arts_mobile/core/format.dart';
import 'package:flutter_test/flutter_test.dart';

// Unit tests of the display formats (same as the website: English, USD). Run: flutter test
void main() {
  test('dates of a competition: the time only when one was chosen', () {
    expect(formatStart(DateTime(2026, 12, 21)), '21 Dec 2026');
    expect(formatStart(DateTime(2026, 12, 21, 16, 30)), '21 Dec 2026, 16:30');
    expect(formatEnd(DateTime(2026, 12, 21, 23, 59, 59)), '21 Dec 2026');
    expect(formatEnd(DateTime(2026, 12, 21, 16, 30)), '21 Dec 2026, 16:30');
    expect(formatEnd(DateTime(2026, 12, 21)), '21 Dec 2026');
    expect(closesToday(DateTime(2026, 12, 21, 16, 30), otherwise: 'Last day'), 'Closes today, 16:30');
    expect(closesToday(DateTime(2026, 12, 21, 23, 59, 59), otherwise: 'Last day'), 'Last day');
    expect(startsToday(DateTime(2026, 12, 21, 16, 30)), 'Starts today, 16:30');
  });

  test('prizeText: no amount for an award without money', () {
    expect(prizeText(200, before: ' · '), ' · \$200');
    expect(prizeText(0, before: ' · '), '');
  });

  test('formatMoney: US dollars with comma separators, cents only when needed', () {
    expect(formatMoney(2000000), '\$2,000,000');
    expect(formatMoney(500), '\$500');
    expect(formatMoney(0), '\$0');
    expect(formatMoney(1234.5), '\$1,234.50');
    expect(formatMoney(-20), '-\$20');
  });

  test('formatDate as dd MMM yyyy', () {
    expect(formatDate(DateTime(2026, 3, 7)), '07 Mar 2026');
    expect(formatDateTime(DateTime(2026, 11, 9, 14, 5)), '09 Nov 2026 14:05');
  });
}
