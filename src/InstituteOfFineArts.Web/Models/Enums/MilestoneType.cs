namespace InstituteOfFineArts.Web.Models.Enums;

/// <summary>
/// What a milestone of a competition's timeline does (BR-29). Every type except <see cref="OTHER"/> is a fixed date of the
/// competition (once each, required on the form) that the system acts on. The submission period is not a milestone row:
/// it is the competition's start date (submissions open) and end date (submissions close).
/// </summary>
public enum MilestoneType
{
    /// <summary>Information only, with a free title (award ceremony, workshop…).</summary>
    OTHER,

    /// <summary>From this day the competition is public; its details and rules follow on the start date.</summary>
    ANNOUNCED,

    /// <summary>First day the jury can grade.</summary>
    GRADING_START,

    /// <summary>The jury can no longer grade after it (23:59:59 of the day unless a time was chosen).</summary>
    GRADING_END,

    /// <summary>Day the results are announced; published automatically then when the competition says so (BR-29).</summary>
    RESULTS,
}
