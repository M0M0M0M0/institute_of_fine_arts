using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.ViewModels.Common;

/// <summary>What one judge wrote about an entry (rich text).</summary>
/// <param name="Judge">"Judge 1", "Judge 2"… (chair first), without the name</param>
/// <param name="Positive">Strengths</param>
/// <param name="Negative">Weaknesses</param>
/// <param name="Improvement">Areas of improvement</param>
public record JudgeCommentVm(string Judge, string? Positive, string? Negative, string? Improvement);

/// <summary>
/// Model of _JudgeComments.cshtml: a table with one line per judge under each kind of comment. An entry without judges
/// (graded before juries existed, or disqualified) has one text of each kind instead.
/// </summary>
/// <param name="Rating">Result: a disqualified entry shows its reason</param>
/// <param name="Judges">Comments of each judge</param>
/// <param name="Positive">Strengths, used when there are no judges</param>
/// <param name="Negative">Weaknesses or the reason, used when there are no judges</param>
/// <param name="Improvement">Areas of improvement, used when there are no judges</param>
public record JudgeCommentsVm(Rating? Rating, IReadOnlyList<JudgeCommentVm> Judges, string? Positive, string? Negative, string? Improvement)
{
    /// <summary>The kinds of comments that have a text, each with its lines (no judge = one line).</summary>
    public IEnumerable<(string Kind, IReadOnlyList<(string? Judge, string Text)> Lines)> Kinds()
    {
        var disqualified = Rating == Models.Enums.Rating.DISQUALIFIED;
        foreach (var (kind, single, of) in new (string, string?, Func<JudgeCommentVm, string?>)[]
                 {
                     ("Strengths", Positive, j => j.Positive),
                     (disqualified ? "Reason for disqualification" : "Weaknesses", Negative, j => j.Negative),
                     ("Areas of improvement", Improvement, j => j.Improvement),
                 })
        {
            var lines = Judges.Count == 0
                ? [(null, single ?? "")]
                : Judges.Select(j => ((string?)j.Judge, of(j) ?? "")).ToList();
            lines = lines.Where(l => !string.IsNullOrWhiteSpace(l.Item2)).ToList();
            if (lines.Count > 0)
            {
                yield return (kind, lines);
            }
        }
    }
}
