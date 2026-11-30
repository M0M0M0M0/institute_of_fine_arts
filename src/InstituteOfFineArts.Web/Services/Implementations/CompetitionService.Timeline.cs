using InstituteOfFineArts.Web.Data.Configurations;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Timeline of the competition form (BR-29): milestones of the staff, saved with the competition. The submission period is
/// the start / end date (BR-06, BR-07, BR-10); the typed milestones (announced, grading starts / ends, results) are the
/// other dates the system acts on (CompetitionSchedule), each at most once and in order; OTHER is information only.
/// </summary>
public partial class CompetitionService
{
    /// <summary>Most milestones a competition may have.</summary>
    public const int MaxMilestones = 12;

    /// <summary>Errors of a milestone row.</summary>
    public const string MilestoneDateRequiredMessage = "Please enter the date of the milestone";
    public const string MilestoneTitleRequiredMessage = "Please enter a title for the milestone";
    public const string MilestoneTitleTooLongMessage = "A milestone title must be at most 100 characters";
    public const string MilestoneContentTooLongMessage = "A milestone description must be at most 1000 characters";
    public const string MilestoneDateRangeMessage = "The date must be within a year before the start or after the end of the competition";
    public const string TooManyMilestonesMessage = "A competition can have at most 12 milestones";

    public const string MilestoneTypeMessage = "Please choose the kind of milestone";
    public const string MilestoneOnceMessage = "This kind of milestone is already on the timeline";
    public const string AnnouncedAfterStartMessage = "The competition must be announced on or before the day submissions open";
    public const string GradingStartMessage = "Grading can only start after submissions close";
    public const string GradingEndMessage = "Grading must end after submissions close, and not before it starts";
    public const string ResultsMessage = "The results come after submissions close and after grading ends";
    public const string MilestoneInPastMessage = "This date cannot be in the past";
    public const string AlreadyPublicMessage = "The competition is already public, so its announcement cannot be moved to a later day";
    public const string GradingStartedMessage = "Entries have already been graded, so grading cannot start later";

    /// <summary>A valid milestone row: position in the form, id (0 = new) and the cleaned values.</summary>
    private sealed record MilestoneRow(int Index, long Id, MilestoneType Type, DateOnly Date, string Title, string? Content);

    /// <summary>Error key of one field of a milestone row, e.g. "Milestones[1].Date".</summary>
    private static string MilestoneField(int index, string field) => $"{nameof(CompetitionFormVm.Milestones)}[{index}].{field}";

    /// <summary>Milestone rows of the edit form, in date order.</summary>
    private Task<List<CompetitionMilestoneRowVm>> MilestoneRowsAsync(long competitionId)
        => _db.CompetitionMilestones.AsNoTracking()
            .Where(m => m.CompetitionId == competitionId)
            .OrderBy(m => m.Date).ThenBy(m => m.SortOrder).ThenBy(m => m.Id)
            .Select(m => new CompetitionMilestoneRowVm { Id = m.Id, Type = m.Type, Date = m.Date, Title = m.Title, Content = m.Content })
            .ToListAsync();

    /// <summary>Checks the kept rows (not removed, not blank): date near the competition, title, length, count.</summary>
    private static List<MilestoneRow> CheckMilestoneRows(IReadOnlyList<CompetitionMilestoneRowVm> rows, DateOnly start, DateOnly end)
    {
        var result = new List<MilestoneRow>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Remove || row.IsBlank) continue;
            if (!Enum.IsDefined(row.Type))
            {
                throw new BusinessException(MilestoneTypeMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Type)));
            }
            if (row.Type != MilestoneType.OTHER && result.Any(r => r.Type == row.Type))
            {
                throw new BusinessException(MilestoneOnceMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Type)));
            }
            if (row.Date is not { } date)
            {
                throw new BusinessException(MilestoneDateRequiredMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
            if (date < start.AddYears(-1) || date > end.AddYears(1))
            {
                throw new BusinessException(MilestoneDateRangeMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
            // Every type except OTHER has its own title
            var title = row.Type == MilestoneType.OTHER ? Clean(row.Title) : CompetitionSchedule.Label(row.Type);
            if (title == null)
            {
                throw new BusinessException(MilestoneTitleRequiredMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Title)));
            }
            if (title.Length > CompetitionMilestoneConfiguration.CompetitionMilestone_TitleMax)
            {
                throw new BusinessException(MilestoneTitleTooLongMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Title)));
            }
            var content = Clean(row.Content);
            if (content?.Length > CompetitionMilestoneConfiguration.CompetitionMilestone_ContentMax)
            {
                throw new BusinessException(MilestoneContentTooLongMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Content)));
            }
            result.Add(new MilestoneRow(i, row.Id, row.Type, date, title, content));
        }
        if (result.Count > MaxMilestones)
        {
            throw new BusinessException(TooManyMilestonesMessage, MilestoneField(result[MaxMilestones].Index, nameof(CompetitionMilestoneRowVm.Title)));
        }
        return result;
    }

    /// <summary>
    /// The order of the dates the system acts on: announced ≤ submissions open ≤ submissions close &lt; grading starts ≤
    /// grading ends &lt; results. The error is on the date of the row that breaks it.
    /// </summary>
    private static void CheckSchedule(IReadOnlyCollection<MilestoneRow> rows, DateOnly start, DateOnly end)
    {
        MilestoneRow? Row(MilestoneType type) => rows.FirstOrDefault(r => r.Type == type);
        void Ensure(MilestoneRow? row, bool ok, string message)
        {
            if (row != null && !ok)
            {
                throw new BusinessException(message, MilestoneField(row.Index, nameof(CompetitionMilestoneRowVm.Date)));
            }
        }
        var announced = Row(MilestoneType.ANNOUNCED);
        var gradingStart = Row(MilestoneType.GRADING_START);
        var gradingEnd = Row(MilestoneType.GRADING_END);
        var results = Row(MilestoneType.RESULTS);
        Ensure(announced, announced?.Date <= start, AnnouncedAfterStartMessage);
        Ensure(gradingStart, gradingStart?.Date > end, GradingStartMessage);
        Ensure(gradingEnd, gradingEnd?.Date > end && (gradingStart == null || gradingEnd.Date >= gradingStart.Date), GradingEndMessage);
        // Results come at the start of their day and grading ends at the end of its day
        Ensure(results, results?.Date > end && (gradingEnd == null || results.Date > gradingEnd.Date)
                        && (gradingStart == null || results.Date > gradingStart.Date), ResultsMessage);
    }

    /// <summary>A new or moved "grading ends" / "results" date is today or later: the system acts on it at once.</summary>
    private static void EnsureNotPast(MilestoneRow row, DateOnly? before)
    {
        if (row.Type is MilestoneType.GRADING_END or MilestoneType.RESULTS && row.Date != before && row.Date < DateTimeHelper.Today)
        {
            throw new BusinessException(MilestoneInPastMessage, MilestoneField(row.Index, nameof(CompetitionMilestoneRowVm.Date)));
        }
    }

    /// <summary>Milestones of a new competition (added to it before its first save).</summary>
    private static void AddMilestones(Competition competition, IReadOnlyList<CompetitionMilestoneRowVm> rows)
    {
        var kept = CheckMilestoneRows(rows, competition.StartDate, competition.EndDate);
        CheckSchedule(kept, competition.StartDate, competition.EndDate);
        foreach (var row in kept)
        {
            EnsureNotPast(row, null);
            competition.Milestones.Add(new CompetitionMilestone { Type = row.Type, Date = row.Date, Title = row.Title, Content = row.Content, SortOrder = row.Index });
        }
    }

    /// <summary>
    /// Applies the milestone rows of the edit form (saved by the caller's SaveChanges): new rows are added, existing
    /// ones updated, removed ones deleted. Milestones not on the form are left as they are.
    /// </summary>
    /// <returns>The changes for the history: "Milestone added: 30 Nov 2026 – Award ceremony"</returns>
    private async Task<List<string>> SyncMilestonesAsync(long competitionId, IReadOnlyList<CompetitionMilestoneRowVm> rows,
        DateOnly start, DateOnly end)
    {
        var changes = new List<string>();
        var existing = await _db.CompetitionMilestones.Where(m => m.CompetitionId == competitionId).ToListAsync();
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id != 0 && existing.All(m => m.Id != rows[i].Id))
            {
                throw new BusinessException("This milestone does not belong to the competition. Reload the page and try again.",
                    MilestoneField(i, nameof(CompetitionMilestoneRowVm.Title)));
            }
        }
        var kept = CheckMilestoneRows(rows, start, end);
        var untouched = existing.Count(m => rows.All(r => r.Id != m.Id));
        if (kept.Count + untouched > MaxMilestones)
        {
            throw new BusinessException(TooManyMilestonesMessage, MilestoneField(kept[^1].Index, nameof(CompetitionMilestoneRowVm.Title)));
        }

        // The dates as they will be: the rows of the form and the typed milestones that are not on it
        var typed = kept.Concat(existing.Where(m => rows.All(r => r.Id != m.Id))
            .Select(m => new MilestoneRow(0, m.Id, m.Type, m.Date, m.Title, m.Content))).Where(r => r.Type != MilestoneType.OTHER).ToList();
        if (typed.GroupBy(r => r.Type).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            throw new BusinessException(MilestoneOnceMessage, MilestoneField(twice.First().Index, nameof(CompetitionMilestoneRowVm.Type)));
        }
        CheckSchedule(typed, start, end);
        var today = DateTimeHelper.Today;
        var before = CompetitionSchedule.Of(existing);
        foreach (var row in typed)
        {
            EnsureNotPast(row, row.Type == MilestoneType.GRADING_END ? before.GradingEnd : before.Results);
            var field = MilestoneField(row.Index, nameof(CompetitionMilestoneRowVm.Date));
            if (row.Type == MilestoneType.ANNOUNCED && row.Date > today && !before.IsHidden(today))
            {
                throw new BusinessException(AlreadyPublicMessage, field);
            }
            if (row.Type == MilestoneType.GRADING_START && row.Date > today && row.Date != before.GradingStart
                && await _db.JudgeEvaluations.AnyAsync(e => e.Submission.CompetitionId == competitionId))
            {
                throw new BusinessException(GradingStartedMessage, field);
            }
        }

        string Label(DateOnly date, string title) => $"{date.ToString(ChangeDate)} – {title}";
        foreach (var row in rows.Where(r => r.Remove && r.Id != 0))
        {
            var m = existing.Single(x => x.Id == row.Id);
            _db.CompetitionMilestones.Remove(m);
            changes.Add($"Milestone removed: {Label(m.Date, m.Title)}");
        }
        foreach (var row in kept)
        {
            if (row.Id == 0)
            {
                _db.CompetitionMilestones.Add(new CompetitionMilestone
                {
                    CompetitionId = competitionId, Type = row.Type, Date = row.Date, Title = row.Title, Content = row.Content, SortOrder = row.Index,
                });
                changes.Add($"Milestone added: {Label(row.Date, row.Title)}");
                continue;
            }
            var m = existing.Single(x => x.Id == row.Id);
            var was = Label(m.Date, m.Title);
            var after = Label(row.Date, row.Title);
            if (was != after)
            {
                changes.Add($"Milestone changed: {was} → {after}");
            }
            else if (m.Content != row.Content)
            {
                changes.Add($"Milestone changed: {after} (description)");
            }
            if (m.Type != row.Type)
            {
                // Another type = another row: two rows that swap their types must not meet on the unique index (the
                // deletes of a save run before its inserts)
                _db.CompetitionMilestones.Remove(m);
                _db.CompetitionMilestones.Add(new CompetitionMilestone
                {
                    CompetitionId = competitionId, Type = row.Type, Date = row.Date, Title = row.Title, Content = row.Content, SortOrder = row.Index,
                });
                continue;
            }
            m.Date = row.Date;
            m.Title = row.Title;
            m.Content = row.Content;
            m.SortOrder = row.Index;
        }
        return changes;
    }
}
