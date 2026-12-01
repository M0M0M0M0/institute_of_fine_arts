import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_client.dart';
import '../competitions/competitions.dart';
import '../grading/grading.dart';
import '../submissions/submissions.dart';

// ---------------- Models (same as the API DTOs: AwardingDtos.cs) ----------------

/// Status of a given award.
enum IssuedStatus { active, revoked }

IssuedStatus issuedStatusFromJson(String value) =>
    IssuedStatus.values.firstWhere((s) => s.name.toLowerCase() == value.toLowerCase());

/// A competition on the awards tab: past its deadline or published.
class AwardingCompetition {
  const AwardingCompetition({
    required this.id,
    required this.title,
    required this.endDate,
    required this.status,
    required this.submissionCount,
    required this.evaluatedCount,
    required this.totalSlots,
    required this.issuedSlots,
    required this.adjustedAt,
    this.hasCover = false,
  });

  final bool hasCover;
  final int id;
  final String title;
  final DateTime endDate;
  final CompetitionStatus status;
  final int submissionCount;
  final int evaluatedCount;

  /// Number of award slots and how many have been given.
  final int totalSlots;
  final int issuedSlots;
  final DateTime? adjustedAt;

  factory AwardingCompetition.fromJson(Map<String, dynamic> json) => AwardingCompetition(
        id: json['id'] as int,
        title: json['title'] as String,
        endDate: DateTime.parse(json['endDate'] as String),
        status: statusFromJson(json['status'] as String),
        submissionCount: json['submissionCount'] as int,
        evaluatedCount: json['evaluatedCount'] as int,
        totalSlots: json['totalSlots'] as int,
        issuedSlots: json['issuedSlots'] as int,
        adjustedAt: _dateOrNull(json['adjustedAt']),
        hasCover: (json['hasCover'] as bool?) ?? false,
      );
}

/// A given award; [rowVersion] is sent back when editing / deleting / revoking (BR-52).
class IssuedAward {
  const IssuedAward({
    required this.id,
    required this.submissionId,
    required this.submissionTitle,
    required this.studentName,
    required this.studentCode,
    required this.rating,
    required this.issuedDate,
    required this.remarks,
    required this.prizeValue,
    required this.status,
    required this.revokedReason,
    required this.isDelivered,
    required this.deliveredAt,
    required this.rowVersion,
    this.hasThumbnail = true,
  });

  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int id;
  final int submissionId;
  final String submissionTitle;
  final String studentName;
  final String studentCode;
  final SubmissionRating? rating;
  final DateTime issuedDate;
  final String? remarks;
  final num prizeValue;
  final IssuedStatus status;
  final String? revokedReason;
  final bool isDelivered;
  final DateTime? deliveredAt;
  final String rowVersion;

  bool get isActive => status == IssuedStatus.active;

  factory IssuedAward.fromJson(Map<String, dynamic> json) => IssuedAward(
        id: json['id'] as int,
        submissionId: json['submissionId'] as int,
        submissionTitle: json['submissionTitle'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        rating: json['rating'] == null ? null : ratingFromJson(json['rating'] as String),
        issuedDate: DateTime.parse(json['issuedDate'] as String),
        remarks: json['remarks'] as String?,
        prizeValue: json['prizeValue'] as num,
        status: issuedStatusFromJson(json['status'] as String),
        revokedReason: json['revokedReason'] as String?,
        isDelivered: json['isDelivered'] as bool,
        deliveredAt: _dateOrNull(json['deliveredAt']),
        rowVersion: json['rowVersion'] as String,
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

/// A defined award with its slots (given / free) and the awards given.
class AwardSlot {
  const AwardSlot({
    required this.id,
    required this.name,
    required this.rank,
    required this.prizeValue,
    required this.quantity,
    required this.description,
    required this.activeCount,
    required this.remaining,
    required this.issued,
  });

  final int id;
  final String name;
  final int rank;
  final num prizeValue;
  final int quantity;
  final String? description;
  final int activeCount;
  final int remaining;
  final List<IssuedAward> issued;

  factory AwardSlot.fromJson(Map<String, dynamic> json) => AwardSlot(
        id: json['id'] as int,
        name: json['name'] as String,
        rank: json['rank'] as int,
        prizeValue: json['prizeValue'] as num,
        quantity: json['quantity'] as int,
        description: json['description'] as String?,
        activeCount: json['activeCount'] as int,
        remaining: json['remaining'] as int,
        issued: (json['issued'] as List).map((e) => IssuedAward.fromJson(e as Map<String, dynamic>)).toList(),
      );
}

/// Awards of one competition with the publish checklist (BR-08, BR-32).
class AwardingDetail {
  const AwardingDetail({
    required this.id,
    required this.title,
    required this.status,
    required this.submissionCount,
    required this.evaluatedCount,
    required this.pendingEvaluations,
    required this.emptySlots,
    required this.canAward,
    required this.canPublish,
    required this.publishBlockReason,
    required this.isPublished,
    required this.publishedAt,
    this.resultRemarks,
    required this.adjustedAt,
    required this.awards,
    this.canMarkDelivered = true,
    this.canAdjustEvaluation = true,
    this.ranking = const [],
    this.tieWarnings = const [],
  });

  /// Before publishing: awards that equal scores give to more winners than planned (BR-31); an older API sends none.
  final List<String> tieWarnings;

  /// The jury ranking (BR-30, BR-31): before publishing, the awards publishing would give; afterwards the ones given.
  final List<AwardingRank> ranking;

  final int id;
  final String title;
  final CompetitionStatus status;
  final int submissionCount;
  final int evaluatedCount;

  /// Entries not graded yet; must be 0 to publish (BR-08).
  final int pendingEvaluations;

  /// Award slots that stay empty.
  final int emptySlots;
  final bool canAward;
  final bool canPublish;

  /// Whether the system supports marking an award as delivered / adjusting an evaluation after publishing.
  /// An older API does not send these two fields: true by default.
  final bool canMarkDelivered;
  final bool canAdjustEvaluation;

  /// Why the results cannot be published (e.g. "2 submissions have not been graded…"); null when they can.
  final String? publishBlockReason;
  final bool isPublished;
  final DateTime? publishedAt;
  final DateTime? adjustedAt;

  /// Remarks on the results (HTML), kept when the results are reopened; null = none.
  final String? resultRemarks;
  final List<AwardSlot> awards;

  factory AwardingDetail.fromJson(Map<String, dynamic> json) => AwardingDetail(
        id: json['id'] as int,
        title: json['title'] as String,
        status: statusFromJson(json['status'] as String),
        submissionCount: json['submissionCount'] as int,
        evaluatedCount: json['evaluatedCount'] as int,
        pendingEvaluations: json['pendingEvaluations'] as int,
        emptySlots: json['emptySlots'] as int,
        canAward: json['canAward'] as bool,
        canPublish: json['canPublish'] as bool,
        publishBlockReason: json['publishBlockReason'] as String?,
        isPublished: json['isPublished'] as bool,
        publishedAt: _dateOrNull(json['publishedAt']),
        resultRemarks: json['resultRemarks'] as String?,
        adjustedAt: _dateOrNull(json['adjustedAt']),
        awards: (json['awards'] as List).map((e) => AwardSlot.fromJson(e as Map<String, dynamic>)).toList(),
        canMarkDelivered: json['canMarkDelivered'] as bool? ?? true,
        canAdjustEvaluation: json['canAdjustEvaluation'] as bool? ?? true,
        ranking: ((json['ranking'] as List?) ?? const []).map((e) => AwardingRank.fromJson(e as Map<String, dynamic>)).toList(),
        tieWarnings: ((json['tieWarnings'] as List?) ?? const []).cast<String>(),
      );
}

/// One row of the jury ranking: dense [place] (equal averages share it), null for a disqualified entry.
class AwardingRank {
  const AwardingRank({
    required this.submissionId,
    required this.title,
    required this.studentName,
    required this.average,
    required this.rating,
    required this.place,
    required this.awardName,
  });

  final int submissionId;
  final String title;
  final String studentName;
  final double? average;
  final SubmissionRating? rating;
  final int? place;
  final String? awardName;

  factory AwardingRank.fromJson(Map<String, dynamic> json) => AwardingRank(
        submissionId: json['submissionId'] as int,
        title: json['title'] as String,
        studentName: json['studentName'] as String,
        average: (json['average'] as num?)?.toDouble(),
        rating: json['rating'] == null ? null : ratingFromJson(json['rating'] as String),
        place: json['place'] as int?,
        awardName: json['awardName'] as String?,
      );
}

/// An entry that may receive an award (BR-30).
class AwardCandidate {
  const AwardCandidate({
    required this.submissionId,
    required this.title,
    required this.studentName,
    required this.studentCode,
    required this.rating,
    this.hasThumbnail = true,
  });

  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int submissionId;
  final String title;
  final String studentName;
  final String studentCode;
  final SubmissionRating rating;

  factory AwardCandidate.fromJson(Map<String, dynamic> json) => AwardCandidate(
        submissionId: json['submissionId'] as int,
        title: json['title'] as String,
        studentName: json['studentName'] as String,
        studentCode: json['studentCode'] as String,
        rating: ratingFromJson(json['rating'] as String),
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

DateTime? _dateOrNull(Object? value) => value == null ? null : DateTime.parse(value as String);

// ---------------- Pure functions ----------------

/// Progress of the awards, "x/y".
String slotsLabel(int issued, int total) => '$issued/$total';

/// Checks a required reason; null when valid. The server still decides.
String? validateReason(String reason) => reason.trim().isEmpty ? 'Please enter a reason' : null;

/// Message asking to confirm the slots that stay empty when publishing.
String emptySlotsMessage(int emptySlots) => '$emptySlots award ${emptySlots == 1 ? 'slot is' : 'slots are'} still empty. Tick the box to confirm leaving ${emptySlots == 1 ? 'it' : 'them'} empty.';

// ---------------- Repository ----------------

class AwardingRepository {
  AwardingRepository(this._dio);

  final Dio _dio;

  static const _base = '/api/staff/awarding';

  /// GET /api/staff/awarding/competitions
  Future<List<AwardingCompetition>> competitions() => guardApi(() async {
        final res = await _dio.get<List<dynamic>>('$_base/competitions');
        return res.data!.map((e) => AwardingCompetition.fromJson(e as Map<String, dynamic>)).toList();
      });

  /// GET /api/staff/awarding/competitions/{id}
  Future<AwardingDetail> detail(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('$_base/competitions/$id');
        return AwardingDetail.fromJson(res.data!);
      });

  /// GET /api/staff/awarding/competitions/{id}/candidates
  Future<List<AwardCandidate>> candidates(int id) => guardApi(() async {
        final res = await _dio.get<List<dynamic>>('$_base/competitions/$id/candidates');
        return res.data!.map((e) => AwardCandidate.fromJson(e as Map<String, dynamic>)).toList();
      });

  /// POST .../awards: refused by the API (awards come from the ranking, BR-30).
  Future<AwardingDetail> issue(int competitionId,
          {required int awardId, required int submissionId, String? remarks, String? reason}) =>
      guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('$_base/competitions/$competitionId/awards', data: {
          'competitionAwardId': awardId,
          'submissionId': submissionId,
          'remarks': remarks,
          'reason': reason,
        });
        return AwardingDetail.fromJson(res.data!);
      });

  /// PUT .../awards/{id}: the remarks of a given award (BR-32).
  Future<AwardingDetail> update(IssuedAward award,
          {required int awardId, required int submissionId, String? remarks}) =>
      guardApi(() async {
        final res = await _dio.put<Map<String, dynamic>>('$_base/awards/${award.id}', data: {
          'competitionAwardId': awardId,
          'submissionId': submissionId,
          'remarks': remarks,
          'rowVersion': award.rowVersion,
        });
        return AwardingDetail.fromJson(res.data!);
      });

  /// DELETE .../awards/{id}?rowVersion=...: removes an award before publishing.
  Future<AwardingDetail> delete(IssuedAward award) => guardApi(() async {
        final res = await _dio.delete<Map<String, dynamic>>('$_base/awards/${award.id}',
            queryParameters: {'rowVersion': award.rowVersion});
        return AwardingDetail.fromJson(res.data!);
      });

  /// POST .../competitions/{id}/publish; [remarks] = HTML, "" = none
  Future<AwardingDetail> publish(int competitionId, {required String remarks, bool confirmEmptySlots = true}) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('$_base/competitions/$competitionId/publish',
            data: {'confirmEmptySlots': confirmEmptySlots, 'resultRemarks': remarks});
        return AwardingDetail.fromJson(res.data!);
      });

  /// POST .../awards/{id}/revoke: revokes an award after publishing, reason required (BR-33).
  Future<AwardingDetail> revoke(IssuedAward award, String reason) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>('$_base/awards/${award.id}/revoke',
            data: {'reason': reason, 'rowVersion': award.rowVersion});
        return AwardingDetail.fromJson(res.data!);
      });

  /// PUT .../awards/{id}/delivery: not supported by the API (F-M08-05 is not part of this release).
  Future<AwardingDetail> setDelivery(IssuedAward award, bool delivered) => guardApi(() async {
        final res = await _dio.put<Map<String, dynamic>>('$_base/awards/${award.id}/delivery',
            data: {'delivered': delivered, 'rowVersion': award.rowVersion});
        return AwardingDetail.fromJson(res.data!);
      });

  /// GET /api/competitions/{id}/result-adjustment: always empty in this system.
  Future<DateTime?> resultAdjustedAt(int competitionId) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/competitions/$competitionId/result-adjustment');
        return _dateOrNull(res.data!['adjustedAt']);
      });
}

// ---------------- Provider ----------------

final awardingRepositoryProvider = Provider<AwardingRepository>((ref) => AwardingRepository(ref.watch(dioProvider)));

/// CLOSED / GRADED competitions of the awards tab.
final awardingCompetitionsProvider = FutureProvider<List<AwardingCompetition>>(
  (ref) => ref.watch(awardingRepositoryProvider).competitions(),
);

/// Awards and checklist of one competition.
final awardingDetailProvider = FutureProvider.family<AwardingDetail, int>(
  (ref, id) => ref.watch(awardingRepositoryProvider).detail(id),
);

/// Entries that may receive an award (autoDispose: always a fresh list).
final awardCandidatesProvider = FutureProvider.autoDispose.family<List<AwardCandidate>, int>(
  (ref, id) => ref.watch(awardingRepositoryProvider).candidates(id),
);

/// Date the results were adjusted (always null in this system).
final resultAdjustedAtProvider = FutureProvider.family<DateTime?, int>(
  (ref, competitionId) => ref.watch(awardingRepositoryProvider).resultAdjustedAt(competitionId),
);

/// Refreshes everything that depends on the awards: lists, details, candidates, public awards,
/// the student's results, the grading lists. Takes the container so it also works after the widget is disposed
/// (`ProviderScope.containerOf(context)`).
void refreshAwardingData(ProviderContainer c) {
  c.invalidate(awardingCompetitionsProvider);
  c.invalidate(awardingDetailProvider);
  c.invalidate(awardCandidatesProvider);
  c.invalidate(resultAdjustedAtProvider);
  c.invalidate(competitionAwardsProvider);
  c.invalidate(allMySubmissionsProvider);
  c.invalidate(competitionListProvider);
  c.invalidate(gradingCompetitionsProvider);
  c.invalidate(gradingListProvider);
  c.invalidate(gradingDetailProvider);
  c.invalidate(submissionDetailProvider);
}

/// Drops the awards data when another account signs in.
void resetAwardingData(Ref ref) {
  ref.invalidate(awardingCompetitionsProvider);
  ref.invalidate(awardingDetailProvider);
  ref.invalidate(awardCandidatesProvider);
  ref.invalidate(resultAdjustedAtProvider);
}
