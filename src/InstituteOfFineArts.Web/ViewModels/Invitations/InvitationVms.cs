using InstituteOfFineArts.Web.ViewModels.Common;
using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.ViewModels.Invitations;

/// <summary>What an invitation is today: the stored status, or why a PENDING one can no longer be answered.</summary>
public enum InvitationState
{
    /// <summary>The student can answer.</summary>
    OPEN,

    /// <summary>Agreed.</summary>
    ACCEPTED,

    /// <summary>Refused.</summary>
    DECLINED,

    /// <summary>Taken back by staff, or the exhibition was cancelled.</summary>
    WITHDRAWN,

    /// <summary>The last day to answer has passed, or the exhibition has started.</summary>
    EXPIRED,

    /// <summary>The painting can no longer be shown there (sold, accepted elsewhere at the same time, already sent, disqualified…).</summary>
    UNAVAILABLE,
}

/// <summary>An invitation as shown to staff and to the student.</summary>
public class InvitationVm
{
    public long Id { get; set; }
    public long ExhibitionId { get; set; }
    public string ExhibitionName { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public long SubmissionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool HasThumbnail { get; set; }
    public string CompetitionTitle { get; set; } = string.Empty;
    public Rating? Rating { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateOnly RespondBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? DeclineReason { get; set; }
    public long? EntryId { get; set; }
    public decimal? AskingPrice { get; set; }

    /// <summary>State today.</summary>
    public InvitationState State { get; set; }
}

/// <summary>
/// A painting whose student can be invited. Score = the jury's average (BR-22, BR-28), shown first; the rating is
/// derived from it and shown next to it. Null only for results graded before the jury existed.
/// </summary>
public record InvitationCandidateVm(long Id, string Title, string StudentName, string StudentCode, string CompetitionTitle,
    Rating Rating, bool HasThumbnail, decimal? Score = null, long CompetitionId = 0);

/// <summary>Filters of the list of paintings that can be invited (all optional, combined).</summary>
/// <param name="Painting">Part of the painting's title</param>
/// <param name="Student">Part of the student's name, or of the student code</param>
/// <param name="CompetitionId">Competition of the painting</param>
/// <param name="Q">Any of the above in one word (the app's search box)</param>
public record InvitationCandidateFilter(string? Painting = null, string? Student = null, long? CompetitionId = null, string? Q = null);

/// <summary>A competition in the filter of the invitation form.</summary>
public record InvitationCompetitionOption(long Id, string Title);

/// <summary>Form to invite students: paintings, message, last day to answer.</summary>
public class InviteFormVm
{
    /// <summary>Missing paintings.</summary>
    public const string SelectMessage = "Please choose at least one painting";

    /// <summary>Exhibition.</summary>
    public long ExhibitionId { get; set; }

    /// <summary>Chosen paintings.</summary>
    public List<long> SubmissionIds { get; set; } = [];

    /// <summary>Message to the students.</summary>
    [StringLength(500, ErrorMessage = "The message must be at most 500 characters")]
    [Display(Name = "Message to the students (optional)")]
    public string? Message { get; set; }

    /// <summary>Last day to answer.</summary>
    [Required(ErrorMessage = "Please enter the last day to answer")]
    [Display(Name = "Answer by")]
    public DateOnly? RespondBy { get; set; }

    /// <summary>Filter: part of the painting's title.</summary>
    public string? Painting { get; set; }

    /// <summary>Filter: part of the student's name or code.</summary>
    public string? Student { get; set; }

    /// <summary>Filter: competition of the painting.</summary>
    public long? CompetitionId { get; set; }

    /// <summary>Competitions that have paintings to invite (for the filter).</summary>
    public IReadOnlyList<InvitationCompetitionOption> Competitions { get; set; } = [];

    // Display only
    public string ExhibitionName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>One page of the paintings that can be invited.</summary>
    public PagedResult<InvitationCandidateVm> Candidates { get; set; } = new();

    /// <summary>Page of the list (kept when the form is shown again).</summary>
    public int Page { get; set; } = 1;
}

/// <summary>The student's answer "yes": the price (BR-41).</summary>
public class AcceptInvitationVm
{
    /// <summary>Asking price in USD; not used when <see cref="NotForSale"/>.</summary>
    [Display(Name = "Asking price")]
    public decimal? AskingPrice { get; set; }

    /// <summary>Shown only, not for sale (BR-55).</summary>
    [Display(Name = "Show it only, not for sale")]
    public bool NotForSale { get; set; }
}
