using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Helpers;

namespace InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

/// <summary>
/// Create / edit form of a competition (F-M05-01, F-M05-02). The status is never entered: it follows the dates (BR-07).
/// </summary>
public class CompetitionFormVm : IValidatableObject
{
    /// <summary>Message when the end date is before the start date (TC-M05-02).</summary>
    public const string EndBeforeStartMessage = "End date must be on or after the start date";

    /// <summary>Competition id (0 when creating).</summary>
    public long Id { get; set; }

    /// <summary>Generated code, e.g. CT2026-03 (display only).</summary>
    public string? Code { get; set; }

    /// <summary>Title.</summary>
    [Required(ErrorMessage = "Please enter a title")]
    [StringLength(200, ErrorMessage = "Title must be at most 200 characters")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>Description / theme of the competition: HTML from the rich text editor (BR-50). The service checks the
    /// text length (4000 characters without the tags); this limit is for the HTML.</summary>
    [StringLength(RichText.MaxHtmlLength, ErrorMessage = "Description is too long")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>Rules and conditions: HTML from the rich text editor, like <see cref="Description"/>.</summary>
    [StringLength(RichText.MaxHtmlLength, ErrorMessage = "Rules & conditions is too long")]
    [Display(Name = "Rules & conditions")]
    public string? Rules { get; set; }

    /// <summary>First day students can submit.</summary>
    [Required(ErrorMessage = "Please choose the start date")]
    [DataType(DataType.Date)]
    [Display(Name = "Submissions open")]
    public DateOnly? StartDate { get; set; }

    /// <summary>Last day to submit (deadline 23:59:59 that day, BR-06).</summary>
    [Required(ErrorMessage = "Please choose the end date")]
    [DataType(DataType.Date)]
    [Display(Name = "Submissions close")]
    public DateOnly? EndDate { get; set; }

    /// <summary>Optional cover image (JPG, PNG or WebP ≤ 10 MB).</summary>
    [Display(Name = "Cover image")]
    public IFormFile? CoverImage { get; set; }

    /// <summary>Edit only: remove the current cover image.</summary>
    [Display(Name = "Remove the current cover image")]
    public bool RemoveCover { get; set; }

    /// <summary>Edit only: true when the competition already has a cover (to show it on the form).</summary>
    public bool HasCover { get; set; }

    /// <summary>Edit only: true when entries exist, so only the end date (extend), description, rules and cover can change (BR-10).</summary>
    public bool HasSubmissions { get; set; }

    /// <summary>
    /// Awards of the competition, entered on the same form (one row each). Rows left completely empty are ignored;
    /// rows of existing awards carry their id, and Remove = true deletes them (refused when already given).
    /// </summary>
    public List<CompetitionAwardRowVm> Awards { get; set; } = new();

    /// <summary>Timeline besides the submission dates: typed milestones the system acts on, and other dates (BR-29). Blank rows are ignored.</summary>
    public List<CompetitionMilestoneRowVm> Milestones { get; set; } = new();

    /// <summary>Jury: staff_profile.id of the teachers who grade the entries.</summary>
    public List<long> JudgeIds { get; set; } = new();

    /// <summary>Chair of the jury (one of <see cref="JudgeIds"/>; the only member is the chair).</summary>
    public long? ChairId { get; set; }

    /// <summary>Grading criteria with their weights (adding up to 100 %), in display order. Blank rows are ignored.</summary>
    public List<CompetitionCriterionRowVm> Criteria { get; set; } = new();

    /// <summary>Display only: teachers that can be put on the jury.</summary>
    public IReadOnlyList<JudgeOptionVm> JudgeOptions { get; set; } = [];

    /// <summary>Display only: criteria of the library.</summary>
    public IReadOnlyList<CriterionOptionVm> CriterionOptions { get; set; } = [];

    /// <summary>Display only: entries were graded, so the criteria cannot change.</summary>
    public bool CriteriaLocked { get; set; }

    /// <summary>Checks rules that involve two fields.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate is { } start && EndDate is { } end && end < start)
        {
            yield return new ValidationResult(EndBeforeStartMessage, new[] { nameof(EndDate) });
        }
    }
}
