using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// The dates of a competition the system acts on besides the submission period (BR-29), read from its typed milestones.
/// All are required on the form. A competition made before that may lack some, and a date that is missing changes nothing:
/// it is public, the jury grades from the day after the deadline until the results are published by the staff.
/// The order is: announced ≤ submissions open &lt; submissions close ≤ grading starts &lt; grading ends ≤ results.
/// </summary>
/// <param name="Announced">From when the competition is public</param>
/// <param name="GradingStart">From when the jury can grade</param>
/// <param name="GradingEnd">Until when the jury can grade</param>
/// <param name="Results">When the results are published automatically</param>
public sealed record CompetitionSchedule(DateTime? Announced, DateTime? GradingStart, DateTime? GradingEnd, DateTime? Results)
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

    /// <summary>What happens then, shown on the form and on the timeline when the staff wrote nothing.</summary>
    public static string? Effect(MilestoneType type) => type switch
    {
        MilestoneType.ANNOUNCED => "The competition is shown on the website with its details, rules and awards.",
        MilestoneType.GRADING_START => "The jury can grade the entries from this moment.",
        MilestoneType.GRADING_END => "The jury can no longer grade after this moment.",
        MilestoneType.RESULTS => "The results are published automatically once the whole jury has graded every entry.",
        _ => null,
    };

    /// <summary>The schedule of loaded milestones.</summary>
    public static CompetitionSchedule Of(IEnumerable<CompetitionMilestone> milestones)
    {
        var dates = milestones.Where(m => m.Type != MilestoneType.OTHER).GroupBy(m => m.Type).ToDictionary(g => g.Key, g => g.First().Date);
        DateTime? On(MilestoneType type) => dates.TryGetValue(type, out var date) ? date : null;
        return new CompetitionSchedule(On(MilestoneType.ANNOUNCED), On(MilestoneType.GRADING_START), On(MilestoneType.GRADING_END), On(MilestoneType.RESULTS));
    }

    /// <summary>The schedule of one competition, read from the database.</summary>
    public static async Task<CompetitionSchedule> LoadAsync(AppDbContext db, long competitionId)
        => Of(await db.CompetitionMilestones.AsNoTracking()
            .Where(m => m.CompetitionId == competitionId && m.Type != MilestoneType.OTHER).ToListAsync());

    /// <summary>Not announced yet: only the staff and the jury see the competition.</summary>
    public bool IsHidden(DateTime now) => Announced > now;

    /// <summary>Why the jury cannot grade now, or null (the status of the competition is checked elsewhere, BR-21).</summary>
    public string? GradingBlockedReason(DateTime now)
        => GradingStart > now ? $"Grading starts on {CompetitionTime.Start(GradingStart.Value)}."
            : GradingEnd < now ? $"Grading ended on {CompetitionTime.End(GradingEnd.Value)}. Ask the staff to extend it."
            : null;
}

/// <summary>Queries that follow the schedule.</summary>
public static class CompetitionScheduleQueries
{
    /// <summary>Only the competitions that are public at <paramref name="now"/> (same rule as <see cref="CompetitionSchedule.IsHidden"/>).</summary>
    public static IQueryable<Competition> WhereAnnounced(this IQueryable<Competition> query, DateTime now)
        => query.Where(c => !c.Milestones.Any(m => m.Type == MilestoneType.ANNOUNCED && m.Date > now));
}
