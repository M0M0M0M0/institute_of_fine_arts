import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_client.dart';
import '../../core/format.dart';

// ---------------- Enums and labels ----------------

/// Exhibition status, calculated by the API from the dates and the cancelled flag (BR-42).
enum ExhibitionStatus { upcoming, ongoing, finished, cancelled }

ExhibitionStatus exhibitionStatusFromJson(String value) =>
    ExhibitionStatus.values.firstWhere((s) => s.name.toLowerCase() == value.toLowerCase());

extension ExhibitionStatusView on ExhibitionStatus {
  String get label => switch (this) {
        ExhibitionStatus.upcoming => 'Upcoming',
        ExhibitionStatus.ongoing => 'On now',
        ExhibitionStatus.finished => 'Finished',
        ExhibitionStatus.cancelled => 'Cancelled',
      };

  /// Value sent to the API when filtering (`status=Upcoming`).
  String get apiValue => name[0].toUpperCase() + name.substring(1);
}

/// Status of a painting sent to an exhibition (BR-43).
enum EntryStatus { pending, accepted, rejected, sold, unsold, withdrawn }

EntryStatus entryStatusFromJson(String value) =>
    EntryStatus.values.firstWhere((s) => s.name.toLowerCase() == value.toLowerCase());

extension EntryStatusView on EntryStatus {
  String get label => switch (this) {
        EntryStatus.pending => 'Pending review',
        EntryStatus.accepted => 'Accepted',
        EntryStatus.rejected => 'Rejected',
        EntryStatus.sold => 'Sold',
        EntryStatus.unsold => 'Unsold',
        EntryStatus.withdrawn => 'Withdrawn',
      };

  String get apiValue => name[0].toUpperCase() + name.substring(1);
}

/// Status and payment in one label: SOLD and paid = "Sold · paid".
String entryStatusText(EntryStatus status, bool paid) =>
    status == EntryStatus.sold && paid ? 'Sold · paid' : status.label;

// ---------------- Pure functions ----------------

/// Reads an amount typed by the user in US dollars.
double? parseMoney(String text) {
  // Keep digits and the decimal point ("\$1,250.50" → 1250.5); empty or 0 → null
  final cleaned = text.replaceAll(RegExp(r'[^0-9.]'), '');
  final value = double.tryParse(cleaned);
  return value != null && value > 0 ? value : null;
}

/// Date as yyyy-MM-dd for the API (DateOnly).
String apiDate(DateTime d) =>
    '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

/// Reads a DateOnly "yyyy-MM-dd" of the API.
DateTime? _date(Object? v) => v == null ? null : DateTime.parse(v as String);

double? _num(Object? v) => (v as num?)?.toDouble();

/// The asking price as shown: "$1,200.00", or "Not for sale" for a painting shown only (BR-55).
String askingText(double? price) => price == null ? 'Not for sale' : formatMoney(price);

/// Checks the price in the app; the server still decides (BR-41).
String? validatePrice(String text, {String label = 'a price'}) =>
    parseMoney(text) == null ? 'Please enter $label greater than 0' : null;

/// An amount as typed in a money field, cents kept (200 → "200", 180.5 → "180.50").
String moneyText(double value) => value == value.roundToDouble() ? value.toStringAsFixed(0) : value.toStringAsFixed(2);

// ---------------- Model ----------------

class ExhibitionSummary {
  const ExhibitionSummary({
    required this.id,
    required this.name,
    required this.venue,
    required this.city,
    required this.startDate,
    required this.endDate,
    required this.status,
    required this.daysUntilStart,
    required this.entryCount,
    required this.pendingCount,
  });

  final int id;
  final String name;
  final String venue;
  final String city;
  final DateTime startDate;
  final DateTime endDate;
  final ExhibitionStatus status;
  final int daysUntilStart;
  final int entryCount;
  final int pendingCount;

  factory ExhibitionSummary.fromJson(Map<String, dynamic> json) => ExhibitionSummary(
        id: json['id'] as int,
        name: json['name'] as String,
        venue: json['venue'] as String,
        city: json['city'] as String,
        startDate: DateTime.parse(json['startDate'] as String),
        endDate: DateTime.parse(json['endDate'] as String),
        status: exhibitionStatusFromJson(json['status'] as String),
        daysUntilStart: json['daysUntilStart'] as int,
        entryCount: json['entryCount'] as int,
        pendingCount: json['pendingCount'] as int,
      );
}

/// Exhibition details; the `can*` flags come from the server, the app only shows or hides buttons.
class ExhibitionDetail {
  const ExhibitionDetail({
    required this.id,
    required this.name,
    required this.venue,
    required this.city,
    required this.organizer,
    required this.description,
    required this.startDate,
    required this.endDate,
    required this.status,
    required this.cancelReason,
    required this.entryCount,
    required this.pendingCount,
    required this.acceptedCount,
    required this.soldCount,
    required this.canEdit,
    required this.canDelete,
    required this.canCancel,
    required this.canFinish,
    required this.canSubmitEntries,
    required this.rowVersion,
  });

  final int id;
  final String name;
  final String venue;
  final String city;
  final String? organizer;
  final String? description;
  final DateTime startDate;
  final DateTime endDate;
  final ExhibitionStatus status;
  final String? cancelReason;
  final int entryCount;
  final int pendingCount;
  final int acceptedCount;
  final int soldCount;
  final bool canEdit;
  final bool canDelete;
  final bool canCancel;
  final bool canFinish;
  final bool canSubmitEntries;
  final String rowVersion;

  factory ExhibitionDetail.fromJson(Map<String, dynamic> json) => ExhibitionDetail(
        id: json['id'] as int,
        name: json['name'] as String,
        venue: json['venue'] as String,
        city: json['city'] as String,
        organizer: json['organizer'] as String?,
        description: json['description'] as String?,
        startDate: DateTime.parse(json['startDate'] as String),
        endDate: DateTime.parse(json['endDate'] as String),
        status: exhibitionStatusFromJson(json['status'] as String),
        cancelReason: json['cancelReason'] as String?,
        entryCount: json['entryCount'] as int,
        pendingCount: json['pendingCount'] as int,
        acceptedCount: json['acceptedCount'] as int,
        soldCount: json['soldCount'] as int,
        canEdit: json['canEdit'] as bool,
        canDelete: json['canDelete'] as bool,
        canCancel: json['canCancel'] as bool,
        canFinish: json['canFinish'] as bool,
        canSubmitEntries: json['canSubmitEntries'] as bool,
        rowVersion: json['rowVersion'] as String,
      );
}

/// Data of the create / edit exhibition form.
class ExhibitionInput {
  const ExhibitionInput({
    required this.name,
    required this.venue,
    required this.city,
    required this.organizer,
    required this.description,
    required this.startDate,
    required this.endDate,
    this.rowVersion,
  });

  final String name;
  final String venue;
  final String city;
  final String organizer;
  final String description;
  final DateTime startDate;
  final DateTime endDate;
  final String? rowVersion;

  Map<String, dynamic> toJson() => {
        'name': name.trim(),
        'venue': venue.trim(),
        'city': city.trim(),
        'organizer': organizer.trim(),
        'description': description.trim(),
        'startDate': apiDate(startDate),
        'endDate': apiDate(endDate),
        if (rowVersion != null) 'rowVersion': rowVersion,
      };
}

/// A painting that may be sent to the exhibition (any rating of a published competition, not disqualified – BR-40, BR-43).
class EligibleSubmission {
  const EligibleSubmission({
    required this.id,
    required this.title,
    required this.studentName,
    required this.studentCode,
    required this.competitionTitle,
    this.hasThumbnail = true,
  });

  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int id;
  final String title;
  final String studentName;
  final String studentCode;
  final String competitionTitle;

  factory EligibleSubmission.fromJson(Map<String, dynamic> json) => EligibleSubmission(
        id: json['id'] as int,
        title: json['title'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        competitionTitle: json['competitionTitle'] as String,
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

/// Invitation to put a painting in an exhibition (BR-51); the state is worked out by the API.
enum InvitationState { open, accepted, declined, withdrawn, expired, unavailable }

extension InvitationStateView on InvitationState {
  String get label => switch (this) {
        InvitationState.open => 'Waiting for an answer',
        InvitationState.accepted => 'Accepted',
        InvitationState.declined => 'Declined',
        InvitationState.withdrawn => 'Withdrawn',
        InvitationState.expired => 'Expired',
        InvitationState.unavailable => 'Painting no longer available',
      };
}

class Invitation {
  const Invitation({
    required this.id,
    required this.exhibitionId,
    required this.exhibitionName,
    required this.venue,
    required this.city,
    required this.startDate,
    required this.endDate,
    required this.submissionId,
    required this.title,
    required this.hasThumbnail,
    required this.competitionTitle,
    required this.studentName,
    required this.studentCode,
    required this.message,
    required this.respondBy,
    required this.declineReason,
    required this.entryId,
    required this.askingPrice,
    required this.state,
  });

  final int id;
  final int exhibitionId;
  final String exhibitionName;
  final String venue;
  final String city;
  final DateTime startDate;
  final DateTime endDate;
  final int submissionId;
  final String title;
  final bool hasThumbnail;
  final String competitionTitle;
  final String studentName;
  final String studentCode;
  final String? message;
  final DateTime respondBy;
  final String? declineReason;
  final int? entryId;
  final double? askingPrice;
  final InvitationState state;

  bool get isOpen => state == InvitationState.open;

  factory Invitation.fromJson(Map<String, dynamic> json) => Invitation(
        id: json['id'] as int,
        exhibitionId: json['exhibitionId'] as int,
        exhibitionName: json['exhibitionName'] as String,
        venue: json['venue'] as String,
        city: json['city'] as String,
        startDate: _date(json['startDate'])!,
        endDate: _date(json['endDate'])!,
        submissionId: json['submissionId'] as int,
        title: json['title'] as String,
        hasThumbnail: json['hasThumbnail'] as bool,
        competitionTitle: json['competitionTitle'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        message: json['message'] as String?,
        respondBy: _date(json['respondBy'])!,
        declineReason: json['declineReason'] as String?,
        entryId: json['entryId'] as int?,
        askingPrice: _num(json['askingPrice']),
        state: InvitationState.values.firstWhere((s) => s.name == (json['state'] as String).toLowerCase()),
      );
}

/// One row of the staff list of paintings sent to exhibitions.
class EntryListItem {
  const EntryListItem({
    required this.id,
    required this.exhibitionId,
    required this.exhibitionName,
    required this.submissionTitle,
    required this.studentName,
    required this.studentCode,
    required this.askingPrice,
    required this.status,
    required this.paidToStudent,
    required this.soldPrice,
    required this.statusReason,
    this.submissionId,
    this.hasThumbnail = true,
  });

  /// Id of the submission shown by this entry (for `AuthImage`); null when the API does not say.
  final int? submissionId;
  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int id;
  final int exhibitionId;
  final String exhibitionName;
  final String submissionTitle;
  final String studentName;
  final String studentCode;
  /// Null = shown only, not for sale (BR-55).
  final double? askingPrice;
  final EntryStatus status;
  final bool paidToStudent;
  final double? soldPrice;
  final String? statusReason;

  factory EntryListItem.fromJson(Map<String, dynamic> json) => EntryListItem(
        id: json['id'] as int,
        exhibitionId: json['exhibitionId'] as int,
        exhibitionName: json['exhibitionName'] as String,
        submissionTitle: json['submissionTitle'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        askingPrice: _num(json['askingPrice']),
        status: entryStatusFromJson(json['status'] as String),
        paidToStudent: json['paidToStudent'] as bool,
        soldPrice: _num(json['soldPrice']),
        statusReason: json['statusReason'] as String?,
        submissionId: json['submissionId'] as int?,
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

/// Details of a painting for staff, with the allowed actions.
class EntryDetail {
  const EntryDetail({
    required this.id,
    this.submissionId,
    required this.exhibitionId,
    required this.exhibitionName,
    required this.exhibitionStatus,
    required this.exhibitionStartDate,
    required this.exhibitionEndDate,
    required this.submissionTitle,
    required this.studentName,
    required this.studentCode,
    required this.competitionTitle,
    required this.askingPrice,
    required this.priceSourceNote,
    required this.status,
    required this.statusReason,
    required this.soldPrice,
    required this.soldDate,
    required this.customerId,
    required this.customerName,
    required this.paidToStudent,
    required this.paidAmount,
    required this.paidDate,
    required this.canReview,
    required this.canSell,
    required this.isLateSale,
    required this.canPay,
    required this.rowVersion,
  });

  /// Submission shown by this entry (for `AuthImage`); null when the API does not say.
  final int? submissionId;
  final int id;
  final int exhibitionId;
  final String exhibitionName;
  final ExhibitionStatus exhibitionStatus;
  final DateTime exhibitionStartDate;
  final DateTime exhibitionEndDate;
  final String submissionTitle;
  final String studentName;
  final String studentCode;
  final String competitionTitle;
  /// Null = shown only, not for sale (BR-55).
  final double? askingPrice;
  final String? priceSourceNote;
  final EntryStatus status;
  final String? statusReason;
  final double? soldPrice;
  final DateTime? soldDate;
  final int? customerId;
  final String? customerName;
  final bool paidToStudent;
  final double? paidAmount;
  final DateTime? paidDate;
  final bool canReview;
  final bool canSell;
  final bool isLateSale;
  final bool canPay;
  final String rowVersion;

  factory EntryDetail.fromJson(Map<String, dynamic> json) => EntryDetail(
        id: json['id'] as int,
        exhibitionId: json['exhibitionId'] as int,
        exhibitionName: json['exhibitionName'] as String,
        exhibitionStatus: exhibitionStatusFromJson(json['exhibitionStatus'] as String),
        exhibitionStartDate: DateTime.parse(json['exhibitionStartDate'] as String),
        exhibitionEndDate: DateTime.parse(json['exhibitionEndDate'] as String),
        submissionTitle: json['submissionTitle'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        competitionTitle: json['competitionTitle'] as String,
        askingPrice: _num(json['askingPrice']),
        priceSourceNote: json['priceSourceNote'] as String?,
        status: entryStatusFromJson(json['status'] as String),
        statusReason: json['statusReason'] as String?,
        soldPrice: _num(json['soldPrice']),
        soldDate: _date(json['soldDate']),
        customerId: json['customerId'] as int?,
        customerName: json['customerName'] as String?,
        paidToStudent: json['paidToStudent'] as bool,
        paidAmount: _num(json['paidAmount']),
        paidDate: _date(json['paidDate']),
        canReview: json['canReview'] as bool,
        canSell: json['canSell'] as bool,
        isLateSale: json['isLateSale'] as bool,
        canPay: json['canPay'] as bool,
        rowVersion: json['rowVersion'] as String,
        submissionId: json['submissionId'] as int?,
      );
}

class Customer {
  const Customer({required this.id, required this.fullName, this.phone, this.email});

  final int id;
  final String fullName;
  final String? phone;
  final String? email;

  factory Customer.fromJson(Map<String, dynamic> json) => Customer(
        id: json['id'] as int,
        fullName: json['fullName'] as String,
        phone: json['phone'] as String?,
        email: json['email'] as String?,
      );
}

/// A painting the student sent to an exhibition (F-M09-10).
class StudentEntry {
  const StudentEntry({
    required this.id,
    required this.exhibitionId,
    required this.exhibitionName,
    required this.venue,
    required this.city,
    required this.exhibitionStartDate,
    required this.exhibitionEndDate,
    required this.exhibitionStatus,
    required this.submissionTitle,
    required this.competitionTitle,
    required this.askingPrice,
    required this.status,
    required this.statusReason,
    required this.soldPrice,
    required this.soldDate,
    required this.paidToStudent,
    required this.paidAmount,
    required this.paidDate,
    required this.canEdit,
    required this.rowVersion,
    this.submissionId,
    this.hasThumbnail = true,
  });

  final int? submissionId;
  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int id;
  final int exhibitionId;
  final String exhibitionName;
  final String venue;
  final String city;
  final DateTime exhibitionStartDate;
  final DateTime exhibitionEndDate;
  final ExhibitionStatus exhibitionStatus;
  final String submissionTitle;
  final String competitionTitle;
  /// Null = shown only, not for sale (BR-55).
  final double? askingPrice;
  final EntryStatus status;
  final String? statusReason;
  final double? soldPrice;
  final DateTime? soldDate;
  final bool paidToStudent;
  final double? paidAmount;
  final DateTime? paidDate;

  /// Still PENDING: the student may change the price / withdraw (BR-46).
  final bool canEdit;
  final String rowVersion;

  factory StudentEntry.fromJson(Map<String, dynamic> json) => StudentEntry(
        id: json['id'] as int,
        exhibitionId: json['exhibitionId'] as int,
        exhibitionName: json['exhibitionName'] as String,
        venue: json['venue'] as String,
        city: json['city'] as String,
        exhibitionStartDate: DateTime.parse(json['exhibitionStartDate'] as String),
        exhibitionEndDate: DateTime.parse(json['exhibitionEndDate'] as String),
        exhibitionStatus: exhibitionStatusFromJson(json['exhibitionStatus'] as String),
        submissionTitle: json['submissionTitle'] as String,
        competitionTitle: json['competitionTitle'] as String,
        askingPrice: _num(json['askingPrice']),
        status: entryStatusFromJson(json['status'] as String),
        statusReason: json['statusReason'] as String?,
        soldPrice: _num(json['soldPrice']),
        soldDate: _date(json['soldDate']),
        paidToStudent: json['paidToStudent'] as bool,
        paidAmount: _num(json['paidAmount']),
        paidDate: _date(json['paidDate']),
        canEdit: json['canEdit'] as bool,
        rowVersion: json['rowVersion'] as String,
        submissionId: json['submissionId'] as int?,
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

/// Filters of the staff list (F-M09-09). [paid]: null = all.
class EntryFilter {
  const EntryFilter({this.exhibitionId, this.status, this.paid, this.q = ''});

  final int? exhibitionId;
  final EntryStatus? status;
  final bool? paid;
  final String q;

  Map<String, dynamic> toQuery() => {
        if (exhibitionId != null) 'exhibitionId': exhibitionId,
        if (status != null) 'status': status!.apiValue,
        if (paid != null) 'paid': paid,
        if (q.trim().isNotEmpty) 'q': q.trim(),
      };

  @override
  bool operator ==(Object other) =>
      other is EntryFilter &&
      other.exhibitionId == exhibitionId &&
      other.status == status &&
      other.paid == paid &&
      other.q == q;

  @override
  int get hashCode => Object.hash(exhibitionId, status, paid, q);
}

// ---------------- Repository ----------------

/// What the student allows the institute to do with a painting at exhibitions (BR-55).
enum ExhibitionOffer { none, display, sale }

extension ExhibitionOfferView on ExhibitionOffer {
  String get apiName => name.toUpperCase();

  String get label => switch (this) {
        ExhibitionOffer.none => 'Not offered (invite me)',
        ExhibitionOffer.display => 'Show it, not for sale',
        ExhibitionOffer.sale => 'Show and sell it',
      };

  static ExhibitionOffer parse(Object? v) =>
      ExhibitionOffer.values.firstWhere((o) => o.apiName == (v as String?)?.toUpperCase(), orElse: () => ExhibitionOffer.none);
}

/// One of the student's paintings with the choice for exhibitions.
class OfferItem {
  const OfferItem({required this.id, required this.title, required this.competitionTitle, required this.rating,
      required this.score, required this.hasThumbnail, required this.offer, required this.offerPrice});

  final int id;
  final String title;
  final String competitionTitle;
  final String rating;
  final double? score;
  final bool hasThumbnail;
  final ExhibitionOffer offer;
  final double? offerPrice;

  factory OfferItem.fromJson(Map<String, dynamic> json) => OfferItem(
        id: json['id'] as int,
        title: json['title'] as String,
        competitionTitle: json['competitionTitle'] as String,
        rating: json['rating'] as String,
        score: _num(json['score']),
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
        offer: ExhibitionOfferView.parse(json['offer']),
        offerPrice: _num(json['offerPrice']),
      );
}

/// One page of the student's offers.
class OfferPage {
  const OfferPage({required this.items, required this.page, required this.totalPages, required this.totalCount});

  final List<OfferItem> items;
  final int page;
  final int totalPages;
  final int totalCount;

  factory OfferPage.fromJson(Map<String, dynamic> json) => OfferPage(
        items: (json['items'] as List).map((e) => OfferItem.fromJson(e as Map<String, dynamic>)).toList(),
        page: json['page'] as int,
        totalPages: json['totalPages'] as int,
        totalCount: json['totalCount'] as int,
      );
}

/// A pooled painting the staff can add to an exhibition without an invitation (BR-55).
class PoolItem {
  const PoolItem({required this.id, required this.title, required this.studentName, required this.studentCode,
      required this.competitionTitle, required this.rating, required this.score, required this.hasThumbnail,
      required this.offer, required this.offerPrice});

  final int id;
  final String title;
  final String studentName;
  final String studentCode;
  final String competitionTitle;
  final String rating;
  final double? score;
  final bool hasThumbnail;
  final ExhibitionOffer offer;
  final double? offerPrice;

  factory PoolItem.fromJson(Map<String, dynamic> json) => PoolItem(
        id: json['id'] as int,
        title: json['title'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        competitionTitle: json['competitionTitle'] as String,
        rating: json['rating'] as String,
        score: _num(json['score']),
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
        offer: ExhibitionOfferView.parse(json['offer']),
        offerPrice: _num(json['offerPrice']),
      );
}

/// One page of the pool.
class PoolPage {
  const PoolPage({required this.items, required this.page, required this.totalPages, required this.totalCount});

  final List<PoolItem> items;
  final int page;
  final int totalPages;
  final int totalCount;

  factory PoolPage.fromJson(Map<String, dynamic> json) => PoolPage(
        items: (json['items'] as List).map((e) => PoolItem.fromJson(e as Map<String, dynamic>)).toList(),
        page: json['page'] as int,
        totalPages: json['totalPages'] as int,
        totalCount: json['totalCount'] as int,
      );
}

class ExhibitionRepository {
  ExhibitionRepository(this._dio);

  final Dio _dio;

  List<T> _list<T>(Response<List<dynamic>> res, T Function(Map<String, dynamic>) from) =>
      res.data!.map((e) => from(e as Map<String, dynamic>)).toList();

  // ----- Student -----

  /// GET /api/student/exhibitions
  Future<List<ExhibitionSummary>> studentExhibitions() => guardApi(() async =>
      _list(await _dio.get<List<dynamic>>('/api/student/exhibitions'), ExhibitionSummary.fromJson));

  /// GET /api/student/exhibitions/{id}
  Future<ExhibitionDetail> studentExhibition(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/student/exhibitions/$id');
        return ExhibitionDetail.fromJson(res.data!);
      });

  /// GET /api/student/eligible-submissions?exhibitionId=: the student's paintings that may be sent to that exhibition
  /// (not sent there yet, not accepted at another exhibition held at the same time, never sold – BR-43).
  Future<List<EligibleSubmission>> studentEligible(int exhibitionId) => guardApi(() async => _list(
      await _dio.get<List<dynamic>>('/api/student/eligible-submissions', queryParameters: {'exhibitionId': exhibitionId}),
      EligibleSubmission.fromJson));

  /// GET /api/student/exhibition-entries
  Future<List<StudentEntry>> myEntries() => guardApi(() async =>
      _list(await _dio.get<List<dynamic>>('/api/student/exhibition-entries'), StudentEntry.fromJson));

  /// GET /api/student/exhibition-entries/{id}
  Future<StudentEntry> myEntry(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/student/exhibition-entries/$id');
        return StudentEntry.fromJson(res.data!);
      });

  /// POST /api/student/exhibition-entries → entry PENDING.
  Future<StudentEntry> propose(
          {required int exhibitionId, required int submissionId, double? askingPrice, bool notForSale = false}) =>
      guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/student/exhibition-entries', data: {
          'exhibitionId': exhibitionId,
          'submissionId': submissionId,
          'askingPrice': notForSale ? null : askingPrice,
          'notForSale': notForSale,
        });
        return StudentEntry.fromJson(res.data!);
      });

  /// PUT /api/student/exhibition-entries/{id}: change the price while PENDING (with the RowVersion).
  Future<StudentEntry> updatePrice(int id, double? askingPrice, String rowVersion, {bool notForSale = false}) =>
      guardApi(() async {
        final res = await _dio.put<Map<String, dynamic>>('/api/student/exhibition-entries/$id',
            data: {'askingPrice': notForSale ? null : askingPrice, 'notForSale': notForSale, 'rowVersion': rowVersion});
        return StudentEntry.fromJson(res.data!);
      });

  /// DELETE /api/student/exhibition-entries/{id}: withdraw the proposal.
  Future<void> withdraw(int id) =>
      guardApi(() async => _dio.delete<void>('/api/student/exhibition-entries/$id'));

  // ----- Invitations (BR-51) -----

  /// GET /api/student/invitations: open ones first.
  Future<List<Invitation>> myInvitations() => guardApi(() async =>
      _list(await _dio.get<List<dynamic>>('/api/student/invitations'), Invitation.fromJson));

  /// GET /api/student/invitations/{id}
  Future<Invitation> myInvitation(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/student/invitations/$id');
        return Invitation.fromJson(res.data!);
      });

  /// POST /api/student/invitations/{id}/accept → id of the new exhibition entry.
  Future<int> acceptInvitation(int id, double? askingPrice, {bool notForSale = false}) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/student/invitations/$id/accept',
            data: {'askingPrice': notForSale ? null : askingPrice, 'notForSale': notForSale});
        return res.data!['entryId'] as int;
      });

  /// POST /api/student/invitations/{id}/decline
  Future<void> declineInvitation(int id, String reason) =>
      guardApi(() async => _dio.post<void>('/api/student/invitations/$id/decline', data: {'reason': reason}));

  /// GET /api/staff/exhibitions/{id}/invitations
  Future<List<Invitation>> exhibitionInvitations(int exhibitionId) => guardApi(() async =>
      _list(await _dio.get<List<dynamic>>('/api/staff/exhibitions/$exhibitionId/invitations'), Invitation.fromJson));

  /// GET /api/staff/exhibitions/{id}/invitation-candidates?q=
  Future<List<EligibleSubmission>> invitationCandidates(int exhibitionId, String q) => guardApi(() async => _list(
      await _dio.get<List<dynamic>>('/api/staff/exhibitions/$exhibitionId/invitation-candidates',
          queryParameters: {if (q.trim().isNotEmpty) 'q': q.trim()}),
      EligibleSubmission.fromJson));

  /// POST /api/staff/exhibitions/{id}/invitations → how many were invited.
  Future<int> invite(int exhibitionId, {required List<int> submissionIds, required String message, required DateTime respondBy}) =>
      guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibitions/$exhibitionId/invitations',
            data: {'submissionIds': submissionIds, 'message': message, 'respondBy': apiDate(respondBy)});
        return res.data!['invited'] as int;
      });

  /// POST /api/staff/invitations/{id}/withdraw
  Future<void> withdrawInvitation(int id) =>
      guardApi(() async => _dio.post<void>('/api/staff/invitations/$id/withdraw'));

  // ----- Staff: exhibitions -----

  /// GET /api/staff/exhibitions
  Future<List<ExhibitionSummary>> staffExhibitions({String q = '', ExhibitionStatus? status}) => guardApi(() async =>
      _list(
          await _dio.get<List<dynamic>>('/api/staff/exhibitions', queryParameters: {
            if (q.trim().isNotEmpty) 'q': q.trim(),
            if (status != null) 'status': status.apiValue,
          }),
          ExhibitionSummary.fromJson));

  /// GET /api/staff/exhibitions/{id}
  Future<ExhibitionDetail> staffExhibition(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/staff/exhibitions/$id');
        return ExhibitionDetail.fromJson(res.data!);
      });

  /// POST /api/staff/exhibitions
  Future<ExhibitionDetail> createExhibition(ExhibitionInput input) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibitions', data: input.toJson());
        return ExhibitionDetail.fromJson(res.data!);
      });

  /// PUT /api/staff/exhibitions/{id}
  Future<ExhibitionDetail> updateExhibition(int id, ExhibitionInput input) => guardApi(() async {
        final res = await _dio.put<Map<String, dynamic>>('/api/staff/exhibitions/$id', data: input.toJson());
        return ExhibitionDetail.fromJson(res.data!);
      });

  /// DELETE /api/staff/exhibitions/{id}
  Future<void> deleteExhibition(int id) =>
      guardApi(() async => _dio.delete<void>('/api/staff/exhibitions/$id'));

  /// POST /api/staff/exhibitions/{id}/cancel
  Future<ExhibitionDetail> cancelExhibition(int id, String reason) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibitions/$id/cancel', data: {'reason': reason});
        return ExhibitionDetail.fromJson(res.data!);
      });

  /// POST /api/staff/exhibitions/{id}/finish: ACCEPTED and not sold → UNSOLD.
  Future<ExhibitionDetail> finishExhibition(int id) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibitions/$id/finish');
        return ExhibitionDetail.fromJson(res.data!);
      });

  // ----- Staff: paintings sent to exhibitions -----

  /// GET /api/staff/exhibition-entries
  Future<List<EntryListItem>> entries(EntryFilter filter) => guardApi(() async => _list(
      await _dio.get<List<dynamic>>('/api/staff/exhibition-entries', queryParameters: filter.toQuery()),
      EntryListItem.fromJson));

  /// GET /api/staff/exhibition-entries/{id}
  Future<EntryDetail> entry(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/staff/exhibition-entries/$id');
        return EntryDetail.fromJson(res.data!);
      });

  /// GET /api/staff/eligible-submissions?q=&exhibitionId=: paintings that may be sent to that exhibition (BR-43).
  Future<List<EligibleSubmission>> staffEligible(String q, int exhibitionId) => guardApi(() async => _list(
      await _dio.get<List<dynamic>>('/api/staff/eligible-submissions',
          queryParameters: {if (q.trim().isNotEmpty) 'q': q.trim(), 'exhibitionId': exhibitionId}),
      EligibleSubmission.fromJson));

  // ----- Exhibition pool (BR-55) -----

  /// GET /api/student/exhibition-offers?page=: the student's paintings that can go to exhibitions, with their choice.
  Future<OfferPage> myOffers({int page = 1}) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/student/exhibition-offers', queryParameters: {'page': page});
        return OfferPage.fromJson(res.data!);
      });

  /// PUT /api/student/exhibition-offers/{submissionId}: what the institute may do with the painting.
  Future<void> saveOffer(int submissionId, ExhibitionOffer offer, {double? price}) => guardApi(() async {
        await _dio.put<void>('/api/student/exhibition-offers/$submissionId',
            data: {'offer': offer.apiName, 'offerPrice': offer == ExhibitionOffer.sale ? price : null});
      });

  /// GET /api/staff/exhibitions/{id}/pool?q=&page=: pooled paintings that can go to the exhibition, best score first.
  Future<PoolPage> pool(int exhibitionId, {String q = '', int page = 1}) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/staff/exhibitions/$exhibitionId/pool',
            queryParameters: {if (q.trim().isNotEmpty) 'q': q.trim(), 'page': page});
        return PoolPage.fromJson(res.data!);
      });

  /// POST /api/staff/exhibitions/{id}/pool → how many paintings were added (ACCEPTED at once).
  Future<int> addFromPool(int exhibitionId, List<int> submissionIds) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibitions/$exhibitionId/pool',
            data: {'submissionIds': submissionIds});
        return res.data!['added'] as int;
      });

  /// POST /api/staff/exhibition-entries/{id}/review; the API refuses a missing or outdated [rowVersion] (BR-46, BR-52)
  Future<EntryDetail> review(int id, {required bool accept, required String rowVersion, String? reason}) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibition-entries/$id/review',
            data: {'decision': accept ? 'Accepted' : 'Rejected', 'reason': ?reason, 'rowVersion': rowVersion});
        return EntryDetail.fromJson(res.data!);
      });

  /// POST /api/staff/exhibition-entries/{id}/sell
  Future<EntryDetail> sell(int id, Map<String, dynamic> body) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibition-entries/$id/sell', data: body);
        return EntryDetail.fromJson(res.data!);
      });

  /// POST /api/staff/exhibition-entries/{id}/pay
  Future<EntryDetail> pay(int id, Map<String, dynamic> body) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('/api/staff/exhibition-entries/$id/pay', data: body);
        return EntryDetail.fromJson(res.data!);
      });

  // ----- Buyers -----

  /// GET /api/staff/customers
  Future<List<Customer>> customers(String q) => guardApi(() async => _list(
      await _dio.get<List<dynamic>>('/api/staff/customers', queryParameters: {if (q.trim().isNotEmpty) 'q': q.trim()}),
      Customer.fromJson));
}

// ---------------- Provider ----------------

final exhibitionRepositoryProvider = Provider<ExhibitionRepository>((ref) => ExhibitionRepository(ref.watch(dioProvider)));

// Student
final studentExhibitionsProvider = FutureProvider<List<ExhibitionSummary>>(
  (ref) => ref.watch(exhibitionRepositoryProvider).studentExhibitions(),
);
final studentExhibitionProvider = FutureProvider.family<ExhibitionDetail, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).studentExhibition(id),
);
/// Paintings the student may propose to one exhibition (by exhibition id).
final studentEligibleProvider = FutureProvider.family<List<EligibleSubmission>, int>(
  (ref, exhibitionId) => ref.watch(exhibitionRepositoryProvider).studentEligible(exhibitionId),
);
final myEntriesProvider = FutureProvider<List<StudentEntry>>(
  (ref) => ref.watch(exhibitionRepositoryProvider).myEntries(),
);
final myEntryProvider = FutureProvider.family<StudentEntry, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).myEntry(id),
);

// Staff
final staffExhibitionsProvider = FutureProvider<List<ExhibitionSummary>>(
  (ref) => ref.watch(exhibitionRepositoryProvider).staffExhibitions(),
);
final staffExhibitionProvider = FutureProvider.family<ExhibitionDetail, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).staffExhibition(id),
);
final entriesProvider = FutureProvider.family<List<EntryListItem>, EntryFilter>(
  (ref, filter) => ref.watch(exhibitionRepositoryProvider).entries(filter),
);
final entryDetailProvider = FutureProvider.family<EntryDetail, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).entry(id),
);

final myInvitationsProvider = FutureProvider<List<Invitation>>(
  (ref) => ref.watch(exhibitionRepositoryProvider).myInvitations(),
);
final myInvitationProvider = FutureProvider.family<Invitation, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).myInvitation(id),
);
final exhibitionInvitationsProvider = FutureProvider.family<List<Invitation>, int>(
  (ref, id) => ref.watch(exhibitionRepositoryProvider).exhibitionInvitations(id),
);

/// Refreshes all exhibition data after a write (staff and student side).
/// Takes a [ProviderContainer] so it also works after the screen is closed.
void refreshExhibitionData(ProviderContainer container) {
  container.invalidate(studentExhibitionsProvider);
  container.invalidate(studentExhibitionProvider);
  container.invalidate(studentEligibleProvider);
  container.invalidate(myEntriesProvider);
  container.invalidate(myEntryProvider);
  container.invalidate(staffExhibitionsProvider);
  container.invalidate(staffExhibitionProvider);
  container.invalidate(entriesProvider);
  container.invalidate(entryDetailProvider);
  container.invalidate(myInvitationsProvider);
  container.invalidate(myInvitationProvider);
  container.invalidate(exhibitionInvitationsProvider);
}

/// Drops the exhibition data when another account signs in.
void resetExhibitionData(Ref ref) {
  ref.invalidate(studentExhibitionsProvider);
  ref.invalidate(studentExhibitionProvider);
  ref.invalidate(studentEligibleProvider);
  ref.invalidate(myEntriesProvider);
  ref.invalidate(myEntryProvider);
  ref.invalidate(staffExhibitionsProvider);
  ref.invalidate(staffExhibitionProvider);
  ref.invalidate(entriesProvider);
  ref.invalidate(entryDetailProvider);
  ref.invalidate(myInvitationsProvider);
  ref.invalidate(myInvitationProvider);
  ref.invalidate(exhibitionInvitationsProvider);
}
