using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// The dates of a competition the system acts on besides the submission period (BR-29), read from its typed milestones.
/// All are required on the form. A competition made before that may lack some, and a date that is missing changes nothing:
/// it is public, the jury grades from the day after the deadline until the results are published by the staff.
/// The order is: announced ≤ submissions open ≤ submissions close &lt; grading starts ≤ grading ends &lt; results.
/// </summary>
/// <param name="Announced">First day the competition is public</param>
/// <param name="GradingStart">First day the jury can grade</param>
/// <param name="GradingEnd">Last day the jury can grade</param>
/// <param name="Results">Day the results are published automatically</param>
public sealed record CompetitionSchedule(DateOnly? Announced, DateOnly? GradingStart, DateOnly? GradingEnd, DateOnly? Results)
{
    /// <summary>Labels of the types, also the titles of their milestones.</summary>
    public static string Label(MilestoneType type) => type switch
    {
        MilestoneType.ANNOUNCED => "Competition announced",
        MilestoneType.GRADING_START => "Grading starts",
        MilestoneType.GRADING_END => "Grading ends",
        MilestoneType.RESULTS => "Results announcement",
        _ => "Other",
    };

    /// <summary>What happens on the day, shown on the form and on the timeline when the staff wrote nothing.</summary>
    public static string? Effect(MilestoneType type) => type switch
    {
        MilestoneType.ANNOUNCED => "The competition is shown on the website. Its details and rules follow when submissions open.",
        MilestoneType.GRADING_START => "The jury can grade the entries from this day.",
        MilestoneType.GRADING_END => "Last day the jury can grade (23:59:59).",
        MilestoneType.RESULTS => "The results are published automatically once the whole jury has graded every entry.",
        _ => null,
    };

    /// <summary>The schedule of loaded milestones.</summary>
    public static CompetitionSchedule Of(IEnumerable<CompetitionMilestone> milestones)
    {
        var dates = milestones.Where(m => m.Type != MilestoneType.OTHER).GroupBy(m => m.Type).ToDictionary(g => g.Key, g => g.First().Date);
        DateOnly? On(MilestoneType type) => dates.TryGetValue(type, out var date) ? date : null;
        return new CompetitionSchedule(On(MilestoneType.ANNOUNCED), On(MilestoneType.GRADING_START), On(MilestoneType.GRADING_END), On(MilestoneType.RESULTS));
    }

    /// <summary>The schedule of one competition, read from the database.</summary>
    public static async Task<CompetitionSchedule> LoadAsync(AppDbContext db, long competitionId)
        => Of(await db.CompetitionMilestones.AsNoTracking()
            .Where(m => m.CompetitionId == competitionId && m.Type != MilestoneType.OTHER).ToListAsync());

    /// <summary>Not announced yet: only the staff and the jury see the competition.</summary>
    public bool IsHidden(DateOnly today) => Announced > today;

    /// <summary>Announced, but the description, rules and awards are only published when submissions open.</summary>
    public bool DetailsHidden(DateOnly start, DateOnly today) => Announced != null && today < start;

    /// <summary>Why the jury cannot grade today, or null (the status of the competition is checked elsewhere, BR-21).</summary>
    public string? GradingBlockedReason(DateOnly today)
        => GradingStart > today ? $"Grading starts on {GradingStart:dd MMM yyyy}."
            : GradingEnd < today ? $"Grading ended on {GradingEnd:dd MMM yyyy}. Ask the staff to extend it."
            : null;
}

/// <summary>Queries that follow the schedule.</summary>
public static class CompetitionScheduleQueries
{
    /// <summary>Only the competitions that are public on <paramref name="today"/> (same rule as <see cref="CompetitionSchedule.IsHidden"/>).</summary>
    public static IQueryable<Competition> WhereAnnounced(this IQueryable<Competition> query, DateOnly today)
        => query.Where(c => !c.Milestones.Any(m => m.Type == MilestoneType.ANNOUNCED && m.Date > today));
}
