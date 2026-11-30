import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:fine_arts_mobile/features/exhibitions/exhibitions.dart';
import 'package:flutter_test/flutter_test.dart';

/// Keeps the last request and answers with an error, so only what the app sends is checked.
class _Recorder implements HttpClientAdapter {
  RequestOptions? last;

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(RequestOptions o, Stream<Uint8List>? body, Future<void>? cancel) async {
    last = o;
    return ResponseBody.fromString(jsonEncode({'title': 'stop', 'status': 409}), 409, headers: {
      Headers.contentTypeHeader: ['application/json'],
    });
  }
}

void main() {
  test('accepting and rejecting a proposal send the rowVersion the staff is looking at (BR-46, BR-52)', () async {
    final recorder = _Recorder();
    final repository = ExhibitionRepository(Dio(BaseOptions(baseUrl: 'http://localhost'))..httpClientAdapter = recorder);
    await expectLater(repository.review(7, accept: true, rowVersion: 'v1'), throwsA(anything));
    expect(recorder.last!.data, {'decision': 'Accepted', 'rowVersion': 'v1'});
    await expectLater(repository.review(7, accept: false, rowVersion: 'v2', reason: 'Too large'), throwsA(anything));
    expect(recorder.last!.data, {'decision': 'Rejected', 'reason': 'Too large', 'rowVersion': 'v2'});
  });

  group('parseMoney', () {
    test('reads US dollars: separators and the \$ sign are ignored, cents kept', () {
      expect(parseMoney('2,000'), 2000);
      expect(parseMoney(' \$1,500.50'), 1500.5);
    });

    test('empty or 0 → null (the price must be > 0, BR-41)', () {
      expect(parseMoney(''), isNull);
      expect(parseMoney('0'), isNull);
      expect(parseMoney('abc'), isNull);
    });
  });

  test('validatePrice reports an invalid price', () {
    expect(validatePrice('', label: 'an asking price'), 'Please enter an asking price greater than 0');
    expect(validatePrice('2000000'), isNull);
  });

  test('apiDate is yyyy-MM-dd', () {
    expect(apiDate(DateTime(2026, 7, 5)), '2026-07-05');
  });

  test('moneyText keeps the cents of an amount shown in a money field', () {
    expect(moneyText(200), '200');
    expect(moneyText(180.5), '180.50');
    expect(parseMoney(moneyText(1250.75)), 1250.75);
  });

  test('entryStatusText: SOLD + paid = "Sold · paid"', () {
    expect(entryStatusText(EntryStatus.sold, true), 'Sold · paid');
    expect(entryStatusText(EntryStatus.sold, false), 'Sold');
    expect(entryStatusText(EntryStatus.pending, false), 'Pending review');
  });

  test('enums of the API are read in any case', () {
    expect(entryStatusFromJson('Accepted'), EntryStatus.accepted);
    expect(exhibitionStatusFromJson('Cancelled'), ExhibitionStatus.cancelled);
    expect(EntryStatus.unsold.apiValue, 'Unsold');
  });

  group('EntryFilter', () {
    test('toQuery only sends the filters that are on', () {
      expect(const EntryFilter().toQuery(), isEmpty);
      final q = const EntryFilter(exhibitionId: 3, status: EntryStatus.sold, paid: false, q: ' Lan ').toQuery();
      expect(q, {'exhibitionId': 3, 'status': 'Sold', 'paid': false, 'q': 'Lan'});
    });

    test('compared by value (provider key)', () {
      expect(const EntryFilter(status: EntryStatus.sold), const EntryFilter(status: EntryStatus.sold));
      expect(const EntryFilter(status: EntryStatus.sold), isNot(const EntryFilter(status: EntryStatus.pending)));
    });
  });

  test('ExhibitionInput.toJson trims, sends DateOnly and the RowVersion when editing', () {
    final json = ExhibitionInput(
      name: ' Triển lãm A ',
      venue: 'Phòng 1',
      city: 'Hà Nội',
      organizer: '',
      description: '',
      startDate: DateTime(2026, 8, 1),
      endDate: DateTime(2026, 8, 8),
      rowVersion: 'AAA=',
    ).toJson();
    expect(json['name'], 'Triển lãm A');
    expect(json['startDate'], '2026-08-01');
    expect(json['rowVersion'], 'AAA=');
  });

  test('StudentEntry.fromJson reads the prices, the sale date and the payment', () {
    final e = StudentEntry.fromJson({
      'id': 5,
      'exhibitionId': 2,
      'exhibitionName': 'TL',
      'venue': 'V',
      'city': 'C',
      'exhibitionStartDate': '2026-08-01',
      'exhibitionEndDate': '2026-08-08',
      'exhibitionStatus': 'Ongoing',
      'submissionId': 9,
      'submissionTitle': 'Biển lặng',
      'competitionTitle': 'Mùa hè xanh',
      'askingPrice': 2000000.0,
      'status': 'Sold',
      'statusReason': null,
      'soldPrice': 2500000,
      'soldDate': '2026-08-03',
      'paidToStudent': true,
      'paidAmount': 2500000,
      'paidDate': '2026-08-05',
      'canEdit': false,
      'rowVersion': 'AAA=',
    });
    expect(e.status, EntryStatus.sold);
    expect(e.soldPrice, 2500000);
    expect(e.paidDate, DateTime(2026, 8, 5));
    expect(e.exhibitionStatus, ExhibitionStatus.ongoing);
  });
}
