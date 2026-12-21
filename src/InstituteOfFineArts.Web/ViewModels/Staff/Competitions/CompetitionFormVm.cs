using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Helpers;

namespace InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

/// <summary>
/// Create / edit form of a competition (F-M05-01, F-M05-02). The status is never entered: it follows the dates (BR-07).
/// </summary>
public class CompetitionFormVm : IValidatableObject
{
    /// <summary>Message when submissions close before they open (TC-M05-02).</summary>
    public const string EndBeforeStartMessage = "Submissions must close after they open";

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

    /// <summary>Messages when a fixed date of the timeline is missing (BR-29).</summary>
    public const string AnnouncedRequiredMessage = "Please choose the day the competition is announced";
    public const string GradingStartRequiredMessage = "Please choose the day grading starts";
    public const string GradingEndRequiredMessage = "Please choose the day grading ends";
    public const string ResultsRequiredMessage = "Please choose the day the results are announced";

    /// <summary>First day the competition is public (BR-29).</summary>
    [Required(ErrorMessage = AnnouncedRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Competition announced")]
    public DateOnly? AnnouncedDate { get; set; }

    /// <summary>Optional time of <see cref="AnnouncedDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time the competition is announced")]
    public TimeOnly? AnnouncedTime { get; set; }

    /// <summary>First day students can submit.</summary>
    [Required(ErrorMessage = "Please choose the start date")]
    [DataType(DataType.Date)]
    [Display(Name = "Submissions open")]
    public DateOnly? StartDate { get; set; }

    /// <summary>Optional time of <see cref="StartDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time submissions open")]
    public TimeOnly? StartTime { get; set; }

    /// <summary>Last day to submit (BR-06).</summary>
    [Required(ErrorMessage = "Please choose the end date")]
    [DataType(DataType.Date)]
    [Display(Name = "Submissions close")]
    public DateOnly? EndDate { get; set; }

    /// <summary>Optional time of <see cref="EndDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time submissions close")]
    public TimeOnly? EndTime { get; set; }

    /// <summary>First day the jury can grade (BR-29).</summary>
    [Required(ErrorMessage = GradingStartRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Grading starts")]
    public DateOnly? GradingStartDate { get; set; }

    /// <summary>Optional time of <see cref="GradingStartDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time grading starts")]
    public TimeOnly? GradingStartTime { get; set; }

    /// <summary>Last day the jury can grade (BR-29).</summary>
    [Required(ErrorMessage = GradingEndRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Grading ends")]
    public DateOnly? GradingEndDate { get; set; }

    /// <summary>Optional time of <see cref="GradingEndDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time grading ends")]
    public TimeOnly? GradingEndTime { get; set; }

    /// <summary>Publish the results by themselves at <see cref="Results"/> (BR-29); unticked, only the staff publish them.</summary>
    public bool AutoPublish { get; set; } = true;

    /// <summary>Day the results are announced; published by themselves then when <see cref="AutoPublish"/> (BR-29).</summary>
    [Required(ErrorMessage = ResultsRequiredMessage)]
    [DataType(DataType.Date)]
    [Display(Name = "Results announcement")]
    public DateOnly? ResultsDate { get; set; }

    /// <summary>Optional time of <see cref="ResultsDate"/> (Helpers/CompetitionTime).</summary>
    [DataType(DataType.Time)]
    [Display(Name = "Time the results are announced")]
    public TimeOnly? ResultsTime { get; set; }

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
    public List<CompetitionAwardRowVm> Awards { get; set => field = WithoutMissing(value); } = new();

    /// <summary>The staff's own milestones, anywhere on the timeline (information only, BR-29). Blank rows are ignored.</summary>
    public List<CompetitionMilestoneRowVm> Milestones { get; set => field = WithoutMissing(value); } = new();

    /// <summary>Jury: staff_profile.id of the teachers who grade the entries.</summary>
    public List<long> JudgeIds { get; set; } = new();

    /// <summary>Chair of the jury (one of <see cref="JudgeIds"/>; the only member is the chair, two or more need one).</summary>
    public long? ChairId { get; set; }

    /// <summary>Grading criteria with their weights (adding up to 100 %), in display order. Blank rows are ignored.</summary>
    public List<CompetitionCriterionRowVm> Criteria { get; set => field = WithoutMissing(value); } = new();

    /// <summary>
    /// A tampered form may name a row ("Awards.Index") without sending its fields; model binding makes it null. Removed from
    /// the same list, so the error keys of the other rows stay right.
    /// </summary>
    private static List<T> WithoutMissing<T>(List<T>? rows) where T : class
    {
        rows?.RemoveAll(r => r is null);
        return rows ?? new();
    }

    /// <summary>Moment the competition is announced: without a time 00:00, like everything that begins (BR-29).</summary>
    public DateTime? Announced => From(AnnouncedDate, AnnouncedTime);

    /// <summary>Moment submissions open.</summary>
    public DateTime? Opens => From(StartDate, StartTime);

    /// <summary>Moment submissions close: without a time 23:59:59, like the end of grading (BR-06).</summary>
    public DateTime? Closes => Until(EndDate, EndTime);

    /// <summary>Moment grading starts.</summary>
    public DateTime? GradingStarts => From(GradingStartDate, GradingStartTime);

    /// <summary>Moment grading ends.</summary>
    public DateTime? GradingEnds => Until(GradingEndDate, GradingEndTime);

    /// <summary>Moment the results are announced.</summary>
    public DateTime? Results => From(ResultsDate, ResultsTime);

    private static DateTime? From(DateOnly? date, TimeOnly? time) => date is { } d ? CompetitionTime.From(d, time) : null;

    private static DateTime? Until(DateOnly? date, TimeOnly? time) => date is { } d ? CompetitionTime.Until(d, time) : null;

    /// <summary>Place of an own milestone at this moment: the number of the last fixed date that is not after it (-1 = before the first).</summary>
    /// <param name="moment">Date and time of the milestone</param>
    public int PlaceOf(DateTime moment)
        => Array.FindLastIndex([Announced, Opens, Closes, GradingStarts, GradingEnds, Results], d => d <= moment);

    /// <summary>Display only: teachers that can be put on the jury.</summary>
    public IReadOnlyList<JudgeOptionVm> JudgeOptions { get; set; } = [];

    /// <summary>Display only: criteria of the library.</summary>
    public IReadOnlyList<CriterionOptionVm> CriterionOptions { get; set; } = [];

    /// <summary>Display only: entries were graded, so the criteria cannot change.</summary>
    public bool CriteriaLocked { get; set; }

    /// <summary>Checks rules that involve two fields.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Opens is { } start && Closes is { } end && end <= start)
        {
            yield return new ValidationResult(EndBeforeStartMessage, new[] { nameof(EndDate) });
        }
    }
}
