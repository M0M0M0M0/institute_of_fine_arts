import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../grading/grading.dart' show ScoreSheet;

import '../../core/api_client.dart';
import '../../core/format.dart';
import '../../shared/auth_image.dart';
import '../competitions/competitions.dart';

// ---------------- Models (same as the API DTOs) ----------------

/// Rating of an entry, sent by the API as "Best", "Better"... (F-M07).
enum SubmissionRating { best, better, good, moderate, normal, disqualified }

SubmissionRating ratingFromJson(String value) =>
    SubmissionRating.values.firstWhere((r) => r.name.toLowerCase() == value.toLowerCase());

extension SubmissionRatingView on SubmissionRating {
  /// Label (English, NFR-11).
  String get label => switch (this) {
        SubmissionRating.best => 'Best',
        SubmissionRating.better => 'Better',
        SubmissionRating.good => 'Good',
        SubmissionRating.moderate => 'Moderate',
        SubmissionRating.normal => 'Normal',
        SubmissionRating.disqualified => 'Disqualified',
      };

  /// Value sent to the API when filtering (`rating=Best`).
  String get apiValue => name[0].toUpperCase() + name.substring(1);
}

/// Kind of the text of an entry (BR-19).
enum TextType { poem, quotation, story, other }

TextType textTypeFromJson(String value) =>
    TextType.values.firstWhere((t) => t.name.toLowerCase() == value.toLowerCase());

extension TextTypeView on TextType {
  String get label => switch (this) {
        TextType.poem => 'Poem',
        TextType.quotation => 'Quotation',
        TextType.story => 'Story',
        TextType.other => 'Other',
      };

  /// Value sent to the API (`Poem`, `Quotation`...).
  String get apiValue => name[0].toUpperCase() + name.substring(1);
}

/// One row of "My entries".
class SubmissionListItem {
  const SubmissionListItem({
    required this.id,
    required this.competitionId,
    required this.competitionTitle,
    required this.competitionStatus,
    required this.title,
    required this.submittedAt,
    required this.updatedAt,
    required this.canEdit,
    required this.rating,
    this.hasThumbnail = true,
  });

  /// Whether a thumbnail exists; defaults to true when the API does not say (a submission always has an image).
  final bool hasThumbnail;
  final int id;
  final int competitionId;
  final String competitionTitle;
  final CompetitionStatus competitionStatus;
  final String title;
  final DateTime submittedAt;
  final DateTime? updatedAt;
  final bool canEdit;
  final SubmissionRating? rating;

  factory SubmissionListItem.fromJson(Map<String, dynamic> json) => SubmissionListItem(
        id: json['id'] as int,
        competitionId: json['competitionId'] as int,
        competitionTitle: json['competitionTitle'] as String,
        competitionStatus: statusFromJson(json['competitionStatus'] as String),
        title: json['title'] as String,
        submittedAt: DateTime.parse(json['submittedAt'] as String),
        updatedAt: _dateOrNull(json['updatedAt']),
        canEdit: json['canEdit'] as bool,
        rating: json['rating'] == null ? null : ratingFromJson(json['rating'] as String),
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? true,
      );
}

/// Result and comments of an entry (F-M07).
class SubmissionEvaluation {
  const SubmissionEvaluation({
    required this.rating,
    required this.positivePoints,
    required this.negativePoints,
    required this.improvementAreas,
    required this.evaluatedAt,
  });

  final SubmissionRating rating;
  final String? positivePoints;
  final String? negativePoints;
  final String? improvementAreas;
  final DateTime evaluatedAt;

  factory SubmissionEvaluation.fromJson(Map<String, dynamic> json) => SubmissionEvaluation(
        rating: ratingFromJson(json['rating'] as String),
        positivePoints: json['positivePoints'] as String?,
        negativePoints: json['negativePoints'] as String?,
        improvementAreas: json['improvementAreas'] as String?,
        evaluatedAt: DateTime.parse(json['evaluatedAt'] as String),
      );
}

/// Award given to the entry.
class SubmissionAward {
  const SubmissionAward({required this.awardName, required this.rank});

  final String awardName;
  final int rank;

  factory SubmissionAward.fromJson(Map<String, dynamic> json) =>
      SubmissionAward(awardName: json['awardName'] as String, rank: json['rank'] as int);
}

/// Details of an entry.
class SubmissionDetail {
  const SubmissionDetail({
    required this.id,
    required this.competitionId,
    required this.competitionTitle,
    required this.competitionStatus,
    required this.title,
    required this.description,
    required this.textType,
    required this.textContent,
    required this.publicConsent,
    required this.originalFileName,
    required this.submittedAt,
    required this.updatedAt,
    required this.canEdit,
    required this.evaluation,
    required this.awards,
    this.imageIds = const [],
    this.scoreSheet,
  });

  /// Pictures of the entry (submission_image ids, cover first; BR-18). Empty for older entries.
  final List<int> imageIds;

  /// The jury's score sheet, once the results are published (BR-24).
  final ScoreSheet? scoreSheet;

  final int id;
  final int competitionId;
  final String competitionTitle;
  final CompetitionStatus competitionStatus;
  final String title;
  final String description;
  final TextType textType;
  final String textContent;
  final bool publicConsent;
  final String originalFileName;
  final DateTime submittedAt;
  final DateTime? updatedAt;
  final bool canEdit;
  final SubmissionEvaluation? evaluation;
  final List<SubmissionAward> awards;

  factory SubmissionDetail.fromJson(Map<String, dynamic> json) => SubmissionDetail(
        id: json['id'] as int,
        competitionId: json['competitionId'] as int,
        competitionTitle: json['competitionTitle'] as String,
        competitionStatus: statusFromJson(json['competitionStatus'] as String),
        title: json['title'] as String,
        description: json['description'] as String,
        textType: textTypeFromJson(json['textType'] as String),
        textContent: json['textContent'] as String,
        publicConsent: json['publicConsent'] as bool,
        originalFileName: json['originalFileName'] as String,
        submittedAt: DateTime.parse(json['submittedAt'] as String),
        updatedAt: _dateOrNull(json['updatedAt']),
        canEdit: json['canEdit'] as bool,
        // Not graded: evaluation = null
        evaluation: json['evaluation'] == null
            ? null
            : SubmissionEvaluation.fromJson(json['evaluation'] as Map<String, dynamic>),
        // `awards` missing = no award
        awards: ((json['awards'] as List?) ?? const [])
            .map((e) => SubmissionAward.fromJson(e as Map<String, dynamic>))
            .toList(),
        imageIds: ((json['imageIds'] as List?) ?? const []).map((e) => e as int).toList(),
        scoreSheet: ScoreSheet.fromJsonOrNull(json['scoreSheet']),
      );
}

/// Award of a competition (public API, only once the results are published).
class AwardResult {
  const AwardResult({
    required this.awardName,
    required this.rank,
    required this.studentName,
    required this.paintingTitle,
    required this.prizeValue,
    this.submissionId,
    this.hasThumbnail = false,
  });

  /// Winning submission (public image `/files/submissions/{id}/thumb`); null when the API does not say.
  final int? submissionId;
  final bool hasThumbnail;
  final String awardName;
  final int rank;
  final String studentName;
  final String paintingTitle;
  final num prizeValue;

  factory AwardResult.fromJson(Map<String, dynamic> json) => AwardResult(
        awardName: json['awardName'] as String,
        rank: json['rank'] as int,
        studentName: json['studentName'] as String,
        paintingTitle: json['paintingTitle'] as String,
        prizeValue: json['prizeValue'] as num,
        submissionId: json['submissionId'] as int?,
        hasThumbnail: (json['hasThumbnail'] as bool?) ?? false,
      );
}

DateTime? _dateOrNull(Object? v) => v == null ? null : DateTime.parse(v as String);

// ---------------- Pure functions: picture checks and deadline labels ----------------

/// Largest picture: 10 MB (BR-17).
const maxImageBytes = 10 * 1024 * 1024;

/// Most pictures one entry may have (BR-18).
const maxImagesPerEntry = 5;

/// Accepted picture extensions (BR-16).
const imageExtensions = ['jpg', 'jpeg', 'png', 'webp'];

/// Checks a picture in the app (BR-16, BR-17): JPG, PNG or WebP, at most 10 MB. Returns the error message, or null when valid.
/// The server still decides (it also checks the magic bytes).
String? validateImageFile(String fileName, int sizeBytes) {
  final lower = fileName.toLowerCase();
  if (!imageExtensions.any((e) => lower.endsWith('.$e'))) return 'Only JPG, PNG or WebP pictures are accepted';
  if (sizeBytes <= 0) return 'The image file is empty, please choose another';
  if (sizeBytes > maxImageBytes) return 'The image is larger than 10 MB';
  return null;
}

/// Content type sent for a picture, from its extension.
DioMediaType imageMediaType(String fileName) {
  final lower = fileName.toLowerCase();
  if (lower.endsWith('.png')) return DioMediaType('image', 'png');
  if (lower.endsWith('.webp')) return DioMediaType('image', 'webp');
  return DioMediaType('image', 'jpeg');
}

/// Recommended shortest side of a picture in pixels (BR-17).
const minRecommendedShortSide = 600;

/// Warning for a small picture (BR-17): does not block. Null when the shortest side is large enough.
String? smallImageWarning(int width, int height) {
  final shortSide = width < height ? width : height;
  if (shortSide >= minRecommendedShortSide) return null;
  return 'This image is small ($width×$height px). For a sharp picture use one whose shorter side is at least '
      '$minRecommendedShortSide px. You can still submit it.';
}

/// Deadline label (F-M06-10): days left while open, closed once the deadline has passed.
/// No label for a competition that has not started.
String? deadlineLabel(CompetitionStatus status, int daysLeft, [DateTime? deadline]) {
  switch (status) {
    case CompetitionStatus.ongoing:
      const lastDay = 'Last day to submit';
      return daysLeft <= 0
          ? (deadline == null ? lastDay : closesToday(deadline, otherwise: lastDay))
          : (daysLeft == 1 ? '1 day left' : '$daysLeft days left');
    case CompetitionStatus.closed:
    case CompetitionStatus.graded:
      return 'Submissions closed';
    case CompetitionStatus.upcoming:
      return null;
  }
}

// ---------------- List filter ----------------

/// Filter of "My entries" (F-M06-05).
class SubmissionFilter {
  const SubmissionFilter({this.competitionId, this.q = '', this.from, this.to, this.rating});

  final int? competitionId;
  final String q;
  final DateTime? from;
  final DateTime? to;
  final SubmissionRating? rating;

  /// Whether any filter is on (to choose the right empty message).
  bool get isActive => competitionId != null || q.isNotEmpty || from != null || to != null || rating != null;

  /// Query parameters of the API; dates as yyyy-MM-dd.
  Map<String, dynamic> toQuery() => {
        if (competitionId != null) 'competitionId': competitionId,
        if (q.trim().isNotEmpty) 'q': q.trim(),
        if (from != null) 'from': _ymd(from!),
        if (to != null) 'to': _ymd(to!),
        if (rating != null) 'rating': rating!.apiValue,
      };

  SubmissionFilter copyWith({
    int? Function()? competitionId,
    String? q,
    DateTime? Function()? from,
    DateTime? Function()? to,
    SubmissionRating? Function()? rating,
  }) =>
      SubmissionFilter(
        competitionId: competitionId != null ? competitionId() : this.competitionId,
        q: q ?? this.q,
        from: from != null ? from() : this.from,
        to: to != null ? to() : this.to,
        rating: rating != null ? rating() : this.rating,
      );

  @override
  bool operator ==(Object other) =>
      other is SubmissionFilter &&
      other.competitionId == competitionId &&
      other.q == q &&
      other.from == from &&
      other.to == to &&
      other.rating == rating;

  @override
  int get hashCode => Object.hash(competitionId, q, from, to, rating);
}

String _ymd(DateTime d) =>
    '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

/// Writes a date for the query (exported for tests).
String formatQueryDate(DateTime d) => _ymd(d);

// ---------------- Repository: API calls ----------------

/// A picture chosen on the device, not uploaded yet.
class PickedPicture {
  const PickedPicture({required this.name, required this.bytes});

  final String name;
  final Uint8List bytes;
}

/// Data of one submit / edit sent to the server (multipart).
/// Pictures (BR-18): [pictures] are the new ones (submit: 1 to 5, [coverIndex] picks the cover; edit: the ones to add),
/// [removeImageIds] / [coverImageId] change the current ones. [imageBytes] is the older single picture (on edit it
/// replaces all the current ones).
class SubmissionInput {
  const SubmissionInput({
    required this.title,
    required this.description,
    required this.textType,
    required this.textContent,
    required this.publicConsent,
    this.imageBytes,
    this.imageName,
    this.pictures = const [],
    this.coverIndex = 0,
    this.removeImageIds = const [],
    this.coverImageId,
  });

  final String title;
  final String description;
  final TextType textType;
  final String textContent;
  final bool publicConsent;
  final Uint8List? imageBytes;
  final String? imageName;
  final List<PickedPicture> pictures;
  final int coverIndex;
  final List<int> removeImageIds;
  final int? coverImageId;
}

/// Longer timeouts for the calls that send pictures (up to 5 pictures × 10 MB) over a slow connection.
/// On the web Dio sets xhr.timeout = connectTimeout + receiveTimeout for the WHOLE request (upload included),
/// so the default 10 + 20 seconds would cut a large picture below about 1.4 Mbps.
final _transferOptions = Options(receiveTimeout: const Duration(minutes: 2));

class SubmissionRepository {
  SubmissionRepository(this._dio);

  final Dio _dio;

  /// FormData with the field names of the API; pictures are only added when there are some.
  Future<FormData> _form(SubmissionInput input) async {
    final form = FormData.fromMap({
      'title': input.title,
      'description': input.description,
      'textType': input.textType.apiValue,
      'textContent': input.textContent,
      'publicConsent': input.publicConsent ? 'true' : 'false',
      if (input.pictures.isNotEmpty) 'coverIndex': '${input.coverIndex}',
      if (input.coverImageId != null) 'coverImageId': '${input.coverImageId}',
      if (input.imageBytes != null)
        'image': MultipartFile.fromBytes(
          input.imageBytes!,
          filename: input.imageName ?? 'image.jpg',
          contentType: imageMediaType(input.imageName ?? 'image.jpg'),
        ),
    });
    // Repeated fields bind to the lists of the API form (images, removeImageIds)
    for (final p in input.pictures) {
      form.files.add(MapEntry('images', MultipartFile.fromBytes(p.bytes, filename: p.name, contentType: imageMediaType(p.name))));
    }
    for (final id in input.removeImageIds) {
      form.fields.add(MapEntry('removeImageIds', '$id'));
    }
    return form;
  }

  /// POST /api/competitions/{id}/submissions → 201 details of the entry (UC-03).
  Future<SubmissionDetail> create(int competitionId, SubmissionInput input) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>(
          '/api/competitions/$competitionId/submissions',
          data: await _form(input),
          options: _transferOptions,
        );
        return SubmissionDetail.fromJson(res.data!);
      });

  /// PUT /api/submissions/{id} → 200 details of the entry (UC-04); pictures are optional.
  Future<SubmissionDetail> update(int id, SubmissionInput input) => guardApi(() async {
        final res = await _dio.put<Map<String, dynamic>>(
          '/api/submissions/$id',
          data: await _form(input),
          options: _transferOptions,
        );
        return SubmissionDetail.fromJson(res.data!);
      });

  /// DELETE /api/submissions/{id} → 204.
  Future<void> delete(int id) => guardApi(() async {
        await _dio.delete<void>('/api/submissions/$id');
      });

  /// GET /api/submissions/{id}
  Future<SubmissionDetail> detail(int id) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/submissions/$id');
        return SubmissionDetail.fromJson(res.data!);
      });

  /// GET /api/my/submissions with the filter.
  Future<List<SubmissionListItem>> mine(SubmissionFilter filter) => guardApi(() async {
        final res = await _dio.get<List<dynamic>>('/api/my/submissions', queryParameters: filter.toQuery());
        return res.data!.map((e) => SubmissionListItem.fromJson(e as Map<String, dynamic>)).toList();
      });

  /// GET /api/submissions/{id}/image → JPEG bytes (needs the JWT, so Image.network cannot be used).
  Future<Uint8List> imageBytes(int id, {bool download = false}) => guardApi(() async {
        final res = await _dio.get<List<int>>(
          '/api/submissions/$id/image',
          queryParameters: {'download': download},
          options: Options(responseType: ResponseType.bytes, receiveTimeout: _transferOptions.receiveTimeout),
        );
        return Uint8List.fromList(res.data!);
      });

  /// GET /api/submission-images/{id} → bytes of one picture of an entry (BR-18).
  Future<Uint8List> pictureBytes(int imageId, {bool download = false}) => guardApi(() async {
        final res = await _dio.get<List<int>>(
          '/api/submission-images/$imageId',
          queryParameters: {'download': download},
          options: Options(responseType: ResponseType.bytes, receiveTimeout: _transferOptions.receiveTimeout),
        );
        return Uint8List.fromList(res.data!);
      });

  /// GET /api/competitions/{id}/my-submission → id of the entry, or null.
  Future<int?> mySubmissionId(int competitionId) => guardApi(() async {
        final res = await _dio.get<Map<String, dynamic>>('/api/competitions/$competitionId/my-submission');
        return res.data!['submissionId'] as int?;
      });

  /// GET /api/competitions/{id}/awards (public) → awards given.
  Future<List<AwardResult>> awards(int competitionId) => guardApi(() async {
        final res = await _dio.get<List<dynamic>>('/api/competitions/$competitionId/awards');
        return res.data!.map((e) => AwardResult.fromJson(e as Map<String, dynamic>)).toList();
      });
}

// ---------------- Provider ----------------

final submissionRepositoryProvider =
    Provider<SubmissionRepository>((ref) => SubmissionRepository(ref.watch(dioProvider)));

/// Filter chosen on the "My entries" tab.
class SubmissionFilterNotifier extends Notifier<SubmissionFilter> {
  @override
  SubmissionFilter build() => const SubmissionFilter();

  void set(SubmissionFilter value) => state = value;
}

final submissionFilterProvider =
    NotifierProvider<SubmissionFilterNotifier, SubmissionFilter>(SubmissionFilterNotifier.new);

/// My entries with the current filter.
final mySubmissionsProvider = FutureProvider<List<SubmissionListItem>>((ref) {
  final filter = ref.watch(submissionFilterProvider);
  return ref.watch(submissionRepositoryProvider).mine(filter);
});

/// All my entries, no filter (results).
final allMySubmissionsProvider = FutureProvider<List<SubmissionListItem>>(
  (ref) => ref.watch(submissionRepositoryProvider).mine(const SubmissionFilter()),
);

/// Details of one entry.
final submissionDetailProvider = FutureProvider.family<SubmissionDetail, int>(
  (ref, id) => ref.watch(submissionRepositoryProvider).detail(id),
);

/// Picture of an entry, loaded with Dio (JWT) and kept by Riverpod so it is not loaded again each time.
final submissionImageProvider = FutureProvider.family<Uint8List, int>(
  (ref, id) => ref.watch(submissionRepositoryProvider).imageBytes(id),
);

/// My entry in a competition (null when none).
final mySubmissionIdProvider = FutureProvider.family<int?, int>(
  (ref, competitionId) => ref.watch(submissionRepositoryProvider).mySubmissionId(competitionId),
);

/// Awards of a competition.
final competitionAwardsProvider = FutureProvider.family<List<AwardResult>, int>(
  (ref, competitionId) => ref.watch(submissionRepositoryProvider).awards(competitionId),
);

/// Competitions (for the filter).
final competitionListProvider = FutureProvider<List<CompetitionSummary>>((ref) {
  final dio = ref.watch(dioProvider);
  return guardApi(() async {
    final res = await dio.get<List<dynamic>>('/api/competitions');
    return res.data!.map((e) => CompetitionSummary.fromJson(e as Map<String, dynamic>)).toList();
  });
});

/// Refreshes everything that depends on the entries after a submit / edit / delete (lists, home page…).
void refreshSubmissionData(WidgetRef ref, {int? submissionId, int? competitionId}) {
  ref.invalidate(mySubmissionsProvider);
  ref.invalidate(allMySubmissionsProvider);
  ref.invalidate(homeProvider);
  if (submissionId != null) {
    ref.invalidate(submissionDetailProvider(submissionId));
    ref.invalidate(submissionImageProvider(submissionId));
    ref.invalidate(authImageProvider((submissionId, true)));
    ref.invalidate(authImageProvider((submissionId, false)));
  }
  if (competitionId != null) {
    ref.invalidate(mySubmissionIdProvider(competitionId));
    ref.invalidate(competitionDetailProvider(competitionId));
  }
}

/// Drops the data of the account kept by Riverpod (entries, details, pictures, home page…).
/// Called on sign-in / sign-out so the next account never sees the data of the previous one.
void resetUserScopedData(Ref ref) {
  ref.invalidate(homeProvider);
  ref.invalidate(competitionDetailProvider);
  ref.invalidate(mySubmissionsProvider);
  ref.invalidate(allMySubmissionsProvider);
  ref.invalidate(submissionDetailProvider);
  ref.invalidate(submissionImageProvider);
  ref.invalidate(mySubmissionIdProvider);
  ref.invalidate(competitionAwardsProvider);
  ref.invalidate(submissionFilterProvider);
}
