using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.ViewModels.Common;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Comments of the jury on entries: since juries exist the result row (evaluation) holds the rating and score only, the
/// comments stay with each judge (judge_evaluation). Only the current jury counts (BR-25) and a judge who disqualified
/// the entry gives a reason, not comments.
/// </summary>
public static class JudgeComments
{
    /// <summary>The comments of one entry, chair first.</summary>
    public sealed record Comments(string? Positive, string? Negative, string? Improvement)
    {
        /// <summary>First strengths written (chair first), for short summaries.</summary>
        public string? FirstPositive { get; init; }

        /// <summary>The comments judge by judge, for the comment table.</summary>
        public IReadOnlyList<JudgeCommentVm> Judges { get; init; } = [];
    }

    /// <summary>Comments of the entries that have judge grades, by submission id (several judges: one after the other, without names).</summary>
    /// <param name="db">Database</param>
    /// <param name="submissionIds">Entries</param>
    public static async Task<Dictionary<long, Comments>> LoadAsync(AppDbContext db, IReadOnlyCollection<long> submissionIds)
    {
        var rows = await db.JudgeEvaluations.AsNoTracking()
            .Where(e => submissionIds.Contains(e.SubmissionId) && !e.Disqualified
                        && e.Submission.Competition.Judges.Any(j => j.JudgeId == e.JudgeId))
            .Select(e => new
            {
                e.SubmissionId, e.JudgeId, e.PositivePoints, e.NegativePoints, e.ImprovementAreas,
                Chair = e.Submission.Competition.Judges.Any(j => j.JudgeId == e.JudgeId && j.IsChair),
            })
            .ToListAsync();
        return rows.GroupBy(r => r.SubmissionId).ToDictionary(g => g.Key, g =>
        {
            var judges = g.OrderByDescending(r => r.Chair).ThenBy(r => r.JudgeId).ToList();
            return new Comments(Join(judges.Select(j => j.PositivePoints).ToList()), Join(judges.Select(j => j.NegativePoints).ToList()),
                Join(judges.Select(j => j.ImprovementAreas).ToList()))
            {
                FirstPositive = judges.Select(j => j.PositivePoints).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)),
                Judges = judges.Select((j, i) => new JudgeCommentVm($"Judge {i + 1}", j.PositivePoints, j.NegativePoints, j.ImprovementAreas)).ToList(),
            };
        });
    }

    /// <summary>One judge: the text as it is; several: each under "Judge n" (HTML, sanitized again when shown).</summary>
    private static string? Join(IReadOnlyList<string?> texts)
    {
        if (texts.Count == 1)
        {
            return texts[0];
        }
        var parts = texts.Select((t, i) => string.IsNullOrWhiteSpace(t) ? null : $"<p><strong>Judge {i + 1}</strong></p>{RichText.ToHtml(t)}")
            .Where(t => t != null).ToList();
        return parts.Count == 0 ? null : string.Concat(parts);
    }
}
