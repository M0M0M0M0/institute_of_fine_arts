import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:fine_arts_mobile/core/api_client.dart';
import 'package:fine_arts_mobile/features/competitions/competitions.dart';
import 'package:fine_arts_mobile/features/submissions/submissions.dart';
import 'package:flutter_test/flutter_test.dart';

// Reads the entry JSON of the API contract, 409 errors and the pure functions.

Map<String, dynamic> _listItem({Object? rating = 'Best', bool canEdit = true}) => {
      'id': 7,
      'competitionId': 2,
      'competitionTitle': 'Vẽ mùa xuân',
      'competitionStatus': 'Graded',
      'title': 'Hoa đào',
      'submittedAt': '2026-03-01T09:30:00',
      'updatedAt': null,
      'canEdit': canEdit,
      'rating': rating,
    };

Map<String, dynamic> _detail({Object? evaluation, List<Object> awards = const []}) => {
      'id': 7,
      'competitionId': 2,
      'competitionTitle': 'Vẽ mùa xuân',
      'competitionStatus': 'Ongoing',
      'title': 'Hoa đào',
      'description': 'Mô tả',
      'textType': 'Poem',
      'textContent': 'Xuân về',
      'publicConsent': true,
      'originalFileName': 'hoa.jpg',
      'submittedAt': '2026-03-01T09:30:00',
      'updatedAt': '2026-03-02T10:00:00',
      'canEdit': true,
      'evaluation': evaluation,
      'awards': awards,
    };

DioException _dioError(int status, Object data) => DioException(
      requestOptions: RequestOptions(path: '/x'),
      response: Response(requestOptions: RequestOptions(path: '/x'), statusCode: status, data: data),
    );

void main() {
  group('SubmissionListItem', () {
    test('reads everything with a rating', () {
      final s = SubmissionListItem.fromJson(_listItem());
      expect(s.id, 7);
      expect(s.competitionStatus, CompetitionStatus.graded);
      expect(s.rating, SubmissionRating.best);
      expect(s.updatedAt, isNull);
      expect(s.submittedAt, DateTime(2026, 3, 1, 9, 30));
    });

    test('rating null and canEdit false', () {
      final s = SubmissionListItem.fromJson(_listItem(rating: null, canEdit: false));
      expect(s.rating, isNull);
      expect(s.canEdit, isFalse);
    });
  });

  group('SubmissionDetail', () {
    test('not graded: evaluation null, awards empty', () {
      final d = SubmissionDetail.fromJson(_detail());
      expect(d.evaluation, isNull);
      expect(d.awards, isEmpty);
      expect(d.textType, TextType.poem);
      expect(d.updatedAt, DateTime(2026, 3, 2, 10));
    });

    test('graded with comments (some fields null) and an award', () {
      final d = SubmissionDetail.fromJson(_detail(
        evaluation: {
          'rating': 'Disqualified',
          'positivePoints': 'Màu đẹp',
          'negativePoints': null,
          'improvementAreas': null,
          'evaluatedAt': '2026-03-10T08:00:00',
        },
        awards: [
          {'awardName': 'Giải nhất', 'rank': 1},
        ],
      ));
      expect(d.evaluation!.rating, SubmissionRating.disqualified);
      expect(d.evaluation!.positivePoints, 'Màu đẹp');
      expect(d.evaluation!.negativePoints, isNull);
      expect(d.awards.single.awardName, 'Giải nhất');
      expect(d.awards.single.rank, 1);
    });

    test('awards missing is accepted', () {
      final json = _detail()..remove('awards');
      expect(SubmissionDetail.fromJson(json).awards, isEmpty);
    });
  });

  test('AwardResult (prizeValue decimal or integer)', () {
    final a = AwardResult.fromJson({
      'awardName': 'Giải nhất',
      'rank': 1,
      'studentName': 'Nguyễn An',
      'paintingTitle': 'Hoa đào',
      'prizeValue': 2000000.0,
    });
    expect(a.studentName, 'Nguyễn An');
    expect(a.prizeValue, 2000000);
  });

  group('Labels and API values', () {
    test('rating labels', () {
      expect(SubmissionRating.best.label, 'Best');
      expect(SubmissionRating.better.label, 'Better');
      expect(SubmissionRating.good.label, 'Good');
      expect(SubmissionRating.moderate.label, 'Moderate');
      expect(SubmissionRating.normal.label, 'Normal');
      expect(SubmissionRating.disqualified.label, 'Disqualified');
    });

    test('apiValue starts with a capital letter', () {
      expect(SubmissionRating.disqualified.apiValue, 'Disqualified');
      expect(TextType.quotation.apiValue, 'Quotation');
      expect(TextType.story.label, 'Story');
    });
  });

  group('validateImageFile', () {
    test('accepts jpg/jpeg/png/webp in any case', () {
      expect(validateImageFile('a.jpg', 100), isNull);
      expect(validateImageFile('A.JPEG', 100), isNull);
      expect(validateImageFile('a.PNG', 100), isNull);
      expect(validateImageFile('a.webp', 100), isNull);
    });

    test('refuses other formats', () {
      expect(validateImageFile('a.gif', 100), 'Only JPG, PNG or WebP pictures are accepted');
      expect(validateImageFile('jpg', 100), 'Only JPG, PNG or WebP pictures are accepted');
    });

    test('10 MB limit: exactly 10 MB is fine, one byte more is not', () {
      expect(maxImageBytes, 10 * 1024 * 1024);
      expect(validateImageFile('a.jpg', maxImageBytes), isNull);
      expect(validateImageFile('a.jpg', maxImageBytes + 1), 'The image is larger than 10 MB');
    });

    test('content type follows the extension', () {
      expect(imageMediaType('a.png').toString(), 'image/png');
      expect(imageMediaType('a.WEBP').toString(), 'image/webp');
      expect(imageMediaType('a.jpg').toString(), 'image/jpeg');
    });

    test('refuses an empty file', () {
      expect(validateImageFile('a.jpg', 0), 'The image file is empty, please choose another');
    });
  });

  group('smallImageWarning (BR-17)', () {
    test('no warning when the shortest side is 600 px or more', () {
      expect(smallImageWarning(600, 600), isNull);
      expect(smallImageWarning(4000, 600), isNull);
    });

    test('warning below 600 px, whatever the orientation', () {
      expect(smallImageWarning(599, 2000), contains('599×2000'));
      expect(smallImageWarning(2000, 599), contains('2000×599'));
    });
  });

  group('deadlineLabel', () {
    test('open', () {
      expect(deadlineLabel(CompetitionStatus.ongoing, 3), '3 days left');
      expect(deadlineLabel(CompetitionStatus.ongoing, 0), 'Last day to submit');
    });

    test('closed or published', () {
      expect(deadlineLabel(CompetitionStatus.closed, 0), 'Submissions closed');
      expect(deadlineLabel(CompetitionStatus.graded, 0), 'Submissions closed');
    });

    test('no label when upcoming', () {
      expect(deadlineLabel(CompetitionStatus.upcoming, 10), isNull);
    });
  });

  group('SubmissionFilter', () {
    test('the query only has the filters that are on, dates yyyy-MM-dd', () {
      final f = SubmissionFilter(
        competitionId: 2,
        q: ' hoa ',
        from: DateTime(2026, 3, 1),
        to: DateTime(2026, 3, 31),
        rating: SubmissionRating.good,
      );
      expect(f.toQuery(), {
        'competitionId': 2,
        'q': 'hoa',
        'from': '2026-03-01',
        'to': '2026-03-31',
        'rating': 'Good',
      });
      expect(const SubmissionFilter().toQuery(), isEmpty);
      expect(const SubmissionFilter().isActive, isFalse);
    });

    test('compared by value, copyWith can clear a field', () {
      const a = SubmissionFilter(competitionId: 1);
      expect(a, const SubmissionFilter(competitionId: 1));
      expect(a.copyWith(competitionId: () => null), const SubmissionFilter());
    });
  });

  group('ApiException extensions', () {
    test('409 with submissionId', () {
      final e = ApiException.from(_dioError(409, {
        'title': 'Bạn đã nộp bài cho cuộc thi này',
        'status': 409,
        'submissionId': 12,
      }));
      expect(e.statusCode, 409);
      expect(e.message, 'Bạn đã nộp bài cho cuộc thi này');
      expect(e.submissionId, 12);
      expect(e.extensions.containsKey('title'), isFalse);
    });

    test('submissionId as text is read too', () {
      expect(ApiException.from(_dioError(409, {'title': 'x', 'submissionId': '5'})).submissionId, 5);
    });

    test('error without extensions: submissionId null, same behaviour as before', () {
      final e = ApiException.from(_dioError(400, {
        'title': 'One or more validation errors occurred.',
        'errors': {
          'Title': ['Tiêu đề quá dài'],
        },
      }));
      expect(e.message, 'Tiêu đề quá dài');
      expect(e.submissionId, isNull);
      expect(e.extensions, isEmpty);
    });

    test('a byte error body (ResponseType.bytes) is read as ProblemDetails', () {
      final body = utf8.encode('{"title":"Không tìm thấy ảnh","status":404}');
      final e = ApiException.from(_dioError(404, body));
      expect(e.message, 'Không tìm thấy ảnh');
      expect(e.statusCode, 404);
    });
  });
}
