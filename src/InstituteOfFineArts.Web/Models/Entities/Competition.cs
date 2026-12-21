using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.Models.Entities;

/// <summary>
/// Painting competition (table competition).
/// </summary>
public class Competition : BaseEntity
{
    /// <summary>Competition code, unique. Example: CT2026-01.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Detailed description.</summary>
    public string? Description { get; set; }

    /// <summary>Rules / conditions.</summary>
    public string? Rules { get; set; }

    /// <summary>First day submissions are accepted (from 00:00).</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Submissions close: the deadline, 23:59:59 of the day unless a time was chosen (BR-06).</summary>
    public DateTime EndDate { get; set; }

    /// <summary>Status (BR-07, BR-08).</summary>
    public CompetitionStatus Status { get; set; } = CompetitionStatus.UPCOMING;

    /// <summary>Time the results were published.</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>Id of the staff profile that published the results.</summary>
    public long? PublishedBy { get; set; }

    /// <summary>Relative path of the cover image (saved with File I/O).</summary>
    public string? CoverImagePath { get; set; }

    /// <summary>
    /// The results are published by themselves at the "Results announcement" milestone once the whole jury has graded
    /// (BR-29). True by default; the staff can untick it, then only "Publish results" publishes them.
    /// </summary>
    public bool AutoPublish { get; set; } = true;

    /// <summary>General remarks about the competition.</summary>
    public string? ResultRemarks { get; set; }

    /// <summary>Id of the staff profile that created the competition.</summary>
    public long CreatedBy { get; set; }

    /// <summary>Staff member who created the competition.</summary>
    public StaffProfile CreatedByStaff { get; set; } = null!;

    /// <summary>Staff member who published the results.</summary>
    public StaffProfile? PublishedByStaff { get; set; }

    /// <summary>Planned awards of the competition.</summary>
    public ICollection<CompetitionAward> Awards { get; set; } = new List<CompetitionAward>();

    /// <summary>Submissions.</summary>
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    /// <summary>Jury: the teachers who grade the entries.</summary>
    public ICollection<CompetitionJudge> Judges { get; set; } = new List<CompetitionJudge>();

    /// <summary>Grading criteria with their weights (adding up to 100 %).</summary>
    public ICollection<CompetitionCriterion> Criteria { get; set; } = new List<CompetitionCriterion>();

    /// <summary>Milestones written by the staff (timeline; the typed ones are acted on by the system, BR-29).</summary>
    public ICollection<CompetitionMilestone> Milestones { get; set; } = new List<CompetitionMilestone>();
}
