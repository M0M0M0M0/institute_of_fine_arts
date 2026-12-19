using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>Where a milestone stands compared with today.</summary>
public enum MilestoneState
{
    /// <summary>Already happened.</summary>
    Past,

    /// <summary>The latest milestone that has happened (where the competition is now).</summary>
    Current,

    /// <summary>Still to come.</summary>
    Upcoming,
}

/// <summary>One line of a competition's timeline.</summary>
/// <param name="Date">Day and time</param>
/// <param name="Title">Title</param>
/// <param name="Content">Optional text</param>
/// <param name="IsSystem">True for the dates the system works with (submissions open / close, results published)</param>
/// <param name="State">Past, current or upcoming</param>
public record TimelineItem(DateTime Date, string Title, string? Content, bool IsSystem, MilestoneState State);

/// <summary>
/// The timeline of a competition (step 7, 11/2026): the system dates – submissions open (start date), submissions
/// close (end date), results published (when published) – merged with the milestones of the staff, in date
/// order. A planned "Results announcement" is replaced by the real time once the results are published. The "current" item is the last one that has passed.
/// </summary>
public static class CompetitionTimeline
{
    /// <summary>Title of the start date.</summary>
    public const string OpenTitle = "Submissions open";

    /// <summary>Title of the end date.</summary>
    public const string CloseTitle = "Submissions close";

    /// <summary>Title of the publish date.</summary>
    public const string PublishedTitle = "Results published";

    /// <summary>Builds the timeline.</summary>
    /// <param name="start">Submissions open</param>
    /// <param name="end">Submissions close</param>
    /// <param name="publishedAt">When the results were published, or null</param>
    /// <param name="milestones">Milestones written by the staff</param>
    /// <param name="now">Current time in the institute time zone</param>
    public static IReadOnlyList<TimelineItem> Build(DateTime start, DateTime end, DateTime? publishedAt,
        IEnumerable<CompetitionMilestone> milestones, DateTime now)
    {
        var rows = new List<(DateTime Date, int Order, string Title, string? Content, bool System)>
        {
            (start, -5, OpenTitle, "Students can submit their entry from this moment.", true),
            (end, -4, CloseTitle, "Entries can be submitted and edited until this moment. The jury grades after it.", true),
        };
        if (publishedAt is { } published)
        {
            rows.Add((published, -1, PublishedTitle, "Ratings, comments and awards are public.", true));
        }
        // At the same moment: the fixed dates in their order, then the milestones of the staff
        rows.AddRange(milestones.Where(m => m.Type != MilestoneType.RESULTS || publishedAt == null)
            .Select(m => (m.Date, Order(m), m.Title,
                string.IsNullOrWhiteSpace(m.Content) ? CompetitionSchedule.Effect(m.Type) : m.Content, m.Type != MilestoneType.OTHER)));

        var ordered = rows.OrderBy(r => r.Date).ThenBy(r => r.Order).ToList();
        var current = ordered.FindLastIndex(r => r.Date <= now);
        return ordered.Select((r, i) => new TimelineItem(r.Date, r.Title, string.IsNullOrWhiteSpace(r.Content) ? null : r.Content,
                r.System, i < current ? MilestoneState.Past : i == current ? MilestoneState.Current : MilestoneState.Upcoming))
            .ToList();
    }

    /// <summary>Place among items of the same moment.</summary>
    private static int Order(CompetitionMilestone m) => m.Type switch
    {
        MilestoneType.ANNOUNCED => -6,
        MilestoneType.GRADING_START => -3,
        MilestoneType.GRADING_END => -2,
        MilestoneType.RESULTS => -1,
        _ => m.SortOrder,
    };

    /// <summary>Timeline of a loaded competition (its milestones must be loaded).</summary>
    public static IReadOnlyList<TimelineItem> Of(Competition c, DateTime now)
        => Build(c.StartDate, c.EndDate, c.Status == CompetitionStatus.GRADED ? c.PublishedAt : null, c.Milestones, now);
}
