using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.Models.Entities;

/// <summary>
/// A date on the timeline of a competition (table competition_milestone, step 7 of 11/2026), written by the staff:
/// its <see cref="Type"/> tells what the system does on that day (announced, grading starts / ends, results published
/// automatically – Helpers/CompetitionSchedule, BR-29); OTHER is information only (award ceremony, workshop…). The
/// submission period is <see cref="Competition.StartDate"/> / <see cref="Competition.EndDate"/>, which appear on the
/// timeline by themselves (Helpers/CompetitionTimeline).
/// </summary>
public class CompetitionMilestone : BaseEntity
{
    /// <summary>Competition.</summary>
    public long CompetitionId { get; set; }

    /// <summary>What the milestone does (BR-29).</summary>
    public MilestoneType Type { get; set; } = MilestoneType.OTHER;

    /// <summary>Day and time of the milestone (Helpers/CompetitionTime: without a time 00:00, or 23:59:59 when it ends something).</summary>
    public DateTime Date { get; set; }

    /// <summary>Short title, e.g. "Award ceremony"; the label of the type unless it is OTHER.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>What happens that day (optional), e.g. the place and time of the ceremony.</summary>
    public string? Content { get; set; }

    /// <summary>Order among milestones of the same day (0 first).</summary>
    public int SortOrder { get; set; }

    /// <summary>Competition.</summary>
    public Competition Competition { get; set; } = null!;
}
