using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.ViewModels.Admin.Results;

/// <summary>One published competition on /admin/results (review A7).</summary>
/// <param name="Id">competition.id</param>
/// <param name="Code">Competition code</param>
/// <param name="Title">Competition title</param>
/// <param name="PublishedAt">When the results were published</param>
/// <param name="EntryCount">Number of entries</param>
/// <param name="AwardCount">Awards given</param>
/// <param name="DisqualifiedLater">Entries disqualified after publishing</param>
public record PublishedCompetitionVm(long Id, string Code, string Title, DateTime? PublishedAt, int EntryCount, int AwardCount, int DisqualifiedLater);

/// <summary>A published competition with its results (/admin/results/{id}).</summary>
public class PublishedResultsVm
{
    /// <summary>competition.id</summary>
    public long Id { get; set; }

    /// <summary>Competition code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Competition title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>When the results were published.</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>Entries, best result first, disqualified last.</summary>
    public List<PublishedEntryVm> Entries { get; set; } = new();
}

/// <summary>One entry of a published competition.</summary>
/// <param name="SubmissionId">Entry</param>
/// <param name="Title">Painting title</param>
/// <param name="StudentName">Student</param>
/// <param name="StudentCode">Student code</param>
/// <param name="Rating">Result</param>
/// <param name="Score">Jury average (rounded for display), null when disqualified</param>
/// <param name="AwardName">Award won, or null</param>
/// <param name="DisqualifiedReason">Reason when disqualified after publishing, or null</param>
public record PublishedEntryVm(long SubmissionId, string Title, string StudentName, string StudentCode, Rating? Rating,
    decimal? Score, string? AwardName, string? DisqualifiedReason);

/// <summary>The reason typed for a disqualification or a reopening.</summary>
public class CorrectionReasonVm
{
    /// <summary>Longest reason.</summary>
    public const int MaxLength = 1000;

    /// <summary>Why (required).</summary>
    [Required(ErrorMessage = "Please give the reason.")]
    [StringLength(MaxLength, ErrorMessage = "The reason must be at most 1000 characters.")]
    public string? Reason { get; set; }
}
