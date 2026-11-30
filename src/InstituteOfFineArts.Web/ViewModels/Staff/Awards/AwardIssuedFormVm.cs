using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Validation;

namespace InstituteOfFineArts.Web.ViewModels.Staff.Awards;

/// <summary>
/// Edit form of a given award (F-M08-02): only the issued date and the remarks can change, because the award and its
/// winner come from the jury's scores when the results are published (BR-30, BR-32). The rules are checked here for the
/// form and again in AwardIssuedService.
/// </summary>
public class AwardIssuedFormVm
{
    /// <summary>Longest remarks accepted (the column is nvarchar(max); 1000 keeps the lists readable).</summary>
    public const int MaxRemarksLength = 1000;

    /// <summary>Message when the issued date is empty.</summary>
    public const string IssuedDateRequiredMessage = "Please enter the issued date";

    /// <summary>Message when the remarks are too long.</summary>
    public const string RemarksTooLongMessage = "Remarks must be at most 1000 characters";

    /// <summary>award_issued.id.</summary>
    public long Id { get; set; }

    /// <summary>Version of the record the form was opened with (hidden field, BR-52); null = not checked here.</summary>
    public string? Version { get; set; }

    /// <summary>Competition (always taken from the database, never from the form).</summary>
    public long? CompetitionId { get; set; }

    /// <summary>Award sent by the app's old endpoints; null = unchanged, another one is refused (BR-30).</summary>
    public long? CompetitionAwardId { get; set; }

    /// <summary>Entry sent by the app's old endpoints; null = unchanged, another one is refused (BR-30).</summary>
    public long? SubmissionId { get; set; }

    /// <summary>Date the award is issued (default today).</summary>
    [Required(ErrorMessage = IssuedDateRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Issued date")]
    public DateOnly? IssuedDate { get; set; }

    /// <summary>Remarks about the award / the competition (A-16).</summary>
    [RichTextLength(MaxRemarksLength, ErrorMessage = RemarksTooLongMessage)]
    [Display(Name = "Remarks")]
    public string? Remarks { get; set; }

    /// <summary>Competition title (display only).</summary>
    public string? CompetitionTitle { get; set; }

    /// <summary>Competition code (display only).</summary>
    public string? CompetitionCode { get; set; }

    /// <summary>Competition status calculated for today (display only).</summary>
    public CompetitionStatus? CompetitionStatus { get; set; }

    /// <summary>Award name, e.g. "First Prize" (display only).</summary>
    public string? AwardName { get; set; }

    /// <summary>Rank of the award, 1 = highest (display only).</summary>
    public int AwardRank { get; set; }

    /// <summary>Prize in USD (display only).</summary>
    public decimal PrizeValue { get; set; }

    /// <summary>Title of the winning painting (display only).</summary>
    public string? EntryTitle { get; set; }

    /// <summary>Author of the winning painting (display only).</summary>
    public string? StudentName { get; set; }

    /// <summary>Student code of the author (display only).</summary>
    public string? StudentCode { get; set; }
}

/// <summary>
/// Reason form of the revoke action (BR-33): the reason is required and is written to the log.
/// </summary>
public class RevokeAwardVm
{
    /// <summary>Longest reason accepted.</summary>
    public const int MaxReasonLength = 500;

    /// <summary>Message when the reason is empty (BR-33).</summary>
    public const string ReasonRequiredMessage = "Please enter the reason for revoking this award.";

    /// <summary>Message when the reason is too long.</summary>
    public const string ReasonTooLongMessage = "The reason must be at most 500 characters.";

    /// <summary>Why the award is revoked.</summary>
    [Required(ErrorMessage = ReasonRequiredMessage)]
    [StringLength(MaxReasonLength, ErrorMessage = ReasonTooLongMessage)]
    [Display(Name = "Reason")]
    public string? Reason { get; set; }
}
