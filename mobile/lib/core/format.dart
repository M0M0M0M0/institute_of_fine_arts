// Display formats, the same as the website (English, en-US): dates "09 Nov 2026", money in USD "$1,500".

const _months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

String _two(int n) => n.toString().padLeft(2, '0');

/// Date as "dd MMM yyyy": 2026-11-09 → "09 Nov 2026".
String formatDate(DateTime d) => '${_two(d.day)} ${_months[d.month - 1]} ${d.year}';

/// Date and time as "dd MMM yyyy HH:mm".
String formatDateTime(DateTime d) => '${formatDate(d)} ${_two(d.hour)}:${_two(d.minute)}';

String _time(DateTime d) => '${_two(d.hour)}:${_two(d.minute)}';

/// When something begins: the date, with the time when one was chosen (00:00 is the usual one): "21 Dec 2026, 16:30".
String formatStart(DateTime d) => d.hour == 0 && d.minute == 0 ? formatDate(d) : '${formatDate(d)}, ${_time(d)}';

/// When something ends: the date, with the time unless it lasts until the end of the day (23:59).
String formatEnd(DateTime d) => _wholeDay(d) ? formatDate(d) : '${formatDate(d)}, ${_time(d)}';

/// "Closes today, 16:30" on the last day, or [otherwise] when it lasts until the end of the day.
String closesToday(DateTime end, {required String otherwise}) => _wholeDay(end) ? otherwise : 'Closes today, ${_time(end)}';

/// "Starts today", with the time when one was chosen.
String startsToday(DateTime start) => start.hour == 0 && start.minute == 0 ? 'Starts today' : 'Starts today, ${_time(start)}';

/// 23:59, or 00:00 as sent by an older API (a date without a time).
bool _wholeDay(DateTime end) => (end.hour == 23 && end.minute == 59) || (end.hour == 0 && end.minute == 0);

/// Prize of an award with [before] and [after] around it, or nothing for an award without money (value 0).
String prizeText(num value, {String before = '', String after = ''}) =>
    value > 0 ? '$before${formatMoney(value)}$after' : '';

/// Money in US dollars (A-19), thousands separated by commas, cents only when there are any:
/// 1500 → "$1,500", 1234.5 → "$1,234.50", -20 → "-$20".
String formatMoney(num value) {
  final cents = (value.abs() * 100).round();
  final whole = (cents ~/ 100).toString();
  final buffer = StringBuffer();
  for (var i = 0; i < whole.length; i++) {
    if (i > 0 && (whole.length - i) % 3 == 0) buffer.write(',');
    buffer.write(whole[i]);
  }
  final rest = cents % 100;
  final fraction = rest == 0 ? '' : '.${_two(rest)}';
  return '${value < 0 ? '-' : ''}\$$buffer$fraction';
}
