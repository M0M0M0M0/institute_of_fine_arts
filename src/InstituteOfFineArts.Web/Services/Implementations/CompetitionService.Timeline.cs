using InstituteOfFineArts.Web.Data.Configurations;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Timeline of the competition form (BR-29), saved with the competition. Six dates are fixed and required, in this order:
/// announced, submissions open, submissions close (start / end date, BR-06, BR-07, BR-10), grading starts, grading ends,
/// results – the system acts on them (CompetitionSchedule). A new or changed date is tomorrow at the earliest. Between them the staff may add milestones of their own
/// (workshop, award ceremony…), which are information only.
/// </summary>
public partial class CompetitionService
{
    /// <summary>Most own milestones a competition may have.</summary>
    public const int MaxMilestones = 12;

    /// <summary>Errors of an own milestone.</summary>
    public const string MilestoneDateRequiredMessage = "Please enter the date of the milestone";
    public const string MilestoneTitleRequiredMessage = "Please enter a title for the milestone";
    public const string MilestoneTitleTooLongMessage = "A milestone title must be at most 100 characters";
    public const string MilestoneContentTooLongMessage = "A milestone description must be at most 1000 characters";
    public const string MilestoneDateRangeMessage = "The date must be within a year before the start or after the end of the competition";
    public const string MilestonePlaceMessage = "This date does not fit where the milestone was put. Change the date or move the milestone";
    public const string TooManyMilestonesMessage = "A competition can have at most 12 milestones of its own";

    /// <summary>Errors of the fixed dates.</summary>
    public const string AnnouncedAfterStartMessage = "The competition must be announced on or before the day submissions open";
    public const string GradingStartMessage = "Grading can only start after submissions close";
    public const string GradingEndMessage = "Grading must not end before it starts";
    public const string ResultsMessage = "The results come after grading ends";
    public const string TooSoonMessage = "The earliest date is tomorrow";
    public const string AlreadyPublicMessage = "The competition is already public, so its announcement cannot be moved to a later day";
    public const string GradingStartedMessage = "Entries have already been graded, so grading cannot start later";

    /// <summary>A valid own milestone: position in the form, id (0 = new) and the cleaned values.</summary>
    private sealed record MilestoneRow(int Index, long Id, DateOnly Date, string Title, string? Content);

    /// <summary>A fixed date of the form: its type, value and form field.</summary>
    private sealed record FixedDate(MilestoneType Type, DateOnly Date, string Field);

    /// <summary>Error key of one field of an own milestone, e.g. "Milestones[1].Date".</summary>
    private static string MilestoneField(int index, string field) => $"{nameof(CompetitionFormVm.Milestones)}[{index}].{field}";

    /// <summary>Own milestones of the edit form, in date order.</summary>
    private Task<List<CompetitionMilestoneRowVm>> MilestoneRowsAsync(long competitionId)
        => _db.CompetitionMilestones.AsNoTracking()
            .Where(m => m.CompetitionId == competitionId && m.Type == MilestoneType.OTHER)
            .OrderBy(m => m.Date).ThenBy(m => m.SortOrder).ThenBy(m => m.Id)
            .Select(m => new CompetitionMilestoneRowVm { Id = m.Id, Date = m.Date, Title = m.Title, Content = m.Content })
            .ToListAsync();

    /// <summary>
    /// Fixed dates of the edit form. A competition made before they were required (or whose results were reopened) lacks
    /// some: the announcement and the start of grading are suggested as they worked until now, the others stay empty.
    /// </summary>
    private async Task FillFixedDatesAsync(CompetitionFormVm form, Competition c)
    {
        var dates = await CurrentDatesAsync(c);
        form.AnnouncedDate = dates.Announced;
        form.GradingStartDate = dates.GradingStart;
        form.GradingEndDate = dates.GradingEnd;
        form.ResultsDate = dates.Results;
    }

    /// <summary>The stored dates of a competition, with the suggestions for the ones an older competition lacks.</summary>
    private async Task<CompetitionSchedule> CurrentDatesAsync(Competition c)
    {
        var schedule = await CompetitionSchedule.LoadAsync(_db, c.Id);
        var created = DateOnly.FromDateTime(c.CreatedAt);
        return schedule with
        {
            Announced = schedule.Announced ?? (created < c.StartDate ? created : c.StartDate),
            GradingStart = schedule.GradingStart ?? c.EndDate.AddDays(1),
        };
    }

    /// <summary>
    /// No date of the timeline can be chosen before tomorrow. A date that did not change is kept as it is, otherwise a running
    /// competition could not be edited any more.
    /// </summary>
    /// <param name="form">Form data</param>
    /// <param name="start">Submissions open on the form</param>
    /// <param name="end">Submissions close on the form</param>
    /// <param name="before">The competition as stored and its dates; null when creating</param>
    /// <param name="own">Dates of its own milestones by id; null when creating</param>
    private static void EnsureNotTooSoon(CompetitionFormVm form, DateOnly start, DateOnly end,
        (Competition Competition, CompetitionSchedule Dates)? before, IReadOnlyDictionary<long, DateOnly>? own)
    {
        var tomorrow = DateTimeHelper.Today.AddDays(1);
        void Check(DateOnly? date, DateOnly? stored, string field)
        {
            if (date is { } d && d != stored && d < tomorrow)
            {
                throw new BusinessException(TooSoonMessage, field);
            }
        }
        Check(form.AnnouncedDate, before?.Dates.Announced, nameof(form.AnnouncedDate));
        Check(start, before?.Competition.StartDate, nameof(form.StartDate));
        Check(end, before?.Competition.EndDate, nameof(form.EndDate));
        Check(form.GradingStartDate, before?.Dates.GradingStart, nameof(form.GradingStartDate));
        Check(form.GradingEndDate, before?.Dates.GradingEnd, nameof(form.GradingEndDate));
        Check(form.ResultsDate, before?.Dates.Results, nameof(form.ResultsDate));
        for (var i = 0; i < form.Milestones.Count; i++)
        {
            var row = form.Milestones[i];
            if (!row.Remove)
            {
                Check(row.Date, own != null && own.TryGetValue(row.Id, out var stored) ? stored : null, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
        }
    }

    /// <summary>
    /// The fixed dates of the form: all entered, in order – announced ≤ submissions open ≤ submissions close &lt; grading
    /// starts ≤ grading ends &lt; results (grading ends at the end of its day, results come at the start of theirs).
    /// </summary>
    private static List<FixedDate> CheckFixedDates(CompetitionFormVm form, DateOnly start, DateOnly end)
    {
        static DateOnly Required(DateOnly? date, string field, string message) => date ?? throw new BusinessException(message, field);
        static void Ensure(bool ok, string message, string field)
        {
            if (!ok) throw new BusinessException(message, field);
        }
        var announced = Required(form.AnnouncedDate, nameof(form.AnnouncedDate), CompetitionFormVm.AnnouncedRequiredMessage);
        var gradingStart = Required(form.GradingStartDate, nameof(form.GradingStartDate), CompetitionFormVm.GradingStartRequiredMessage);
        var gradingEnd = Required(form.GradingEndDate, nameof(form.GradingEndDate), CompetitionFormVm.GradingEndRequiredMessage);
        var results = Required(form.ResultsDate, nameof(form.ResultsDate), CompetitionFormVm.ResultsRequiredMessage);

        Ensure(announced <= start, AnnouncedAfterStartMessage, nameof(form.AnnouncedDate));
        Ensure(announced >= start.AddYears(-1), MilestoneDateRangeMessage, nameof(form.AnnouncedDate));
        Ensure(gradingStart > end, GradingStartMessage, nameof(form.GradingStartDate));
        Ensure(gradingEnd >= gradingStart, GradingEndMessage, nameof(form.GradingEndDate));
        Ensure(results > gradingEnd, ResultsMessage, nameof(form.ResultsDate));
        Ensure(results <= end.AddYears(1), MilestoneDateRangeMessage, nameof(form.ResultsDate));
        return
        [
            new(MilestoneType.ANNOUNCED, announced, nameof(form.AnnouncedDate)),
            new(MilestoneType.GRADING_START, gradingStart, nameof(form.GradingStartDate)),
            new(MilestoneType.GRADING_END, gradingEnd, nameof(form.GradingEndDate)),
            new(MilestoneType.RESULTS, results, nameof(form.ResultsDate)),
        ];
    }

    /// <summary>Checks the own milestones that are kept (not removed, not blank): date near the competition and fitting the place the row was dragged to, title, length, count.</summary>
    private static List<MilestoneRow> CheckMilestoneRows(CompetitionFormVm form, DateOnly start, DateOnly end)
    {
        var rows = form.Milestones;
        var result = new List<MilestoneRow>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Remove || row.IsBlank) continue;
            if (row.Date is not { } date)
            {
                throw new BusinessException(MilestoneDateRequiredMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
            if (date < start.AddYears(-1) || date > end.AddYears(1))
            {
                throw new BusinessException(MilestoneDateRangeMessage, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
            var title = Clean(row.Title);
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
            result.Add(new MilestoneRow(i, row.Id, date, title, content));
        }
        foreach (var row in result)
        {
            // A dragged row: between the right fixed dates and in date order with the own milestones around it
            if (rows[row.Index].Place is { } place
                && (form.PlaceOf(row.Date) != place
                    || result.Any(o => rows[o.Index].Place == null && (o.Index < row.Index ? o.Date > row.Date : o.Date < row.Date))))
            {
                throw new BusinessException(MilestonePlaceMessage, MilestoneField(row.Index, nameof(CompetitionMilestoneRowVm.Date)));
            }
        }
        if (result.Count > MaxMilestones)
        {
            throw new BusinessException(TooManyMilestonesMessage, MilestoneField(result[MaxMilestones].Index, nameof(CompetitionMilestoneRowVm.Title)));
        }
        return result;
    }

    /// <summary>Timeline of a new competition (added to it before its first save).</summary>
    private static void AddMilestones(Competition competition, CompetitionFormVm form)
    {
        foreach (var f in CheckFixedDates(form, competition.StartDate, competition.EndDate))
        {
            competition.Milestones.Add(new CompetitionMilestone { Type = f.Type, Date = f.Date, Title = CompetitionSchedule.Label(f.Type) });
        }
        foreach (var row in CheckMilestoneRows(form, competition.StartDate, competition.EndDate))
        {
            competition.Milestones.Add(new CompetitionMilestone { Date = row.Date, Title = row.Title, Content = row.Content, SortOrder = row.Index });
        }
    }

    /// <summary>
    /// Applies the timeline of the edit form (saved by the caller's SaveChanges): the fixed dates are set, own milestones are
    /// added, updated and removed. Own milestones not on the form are left as they are.
    /// </summary>
    /// <returns>The changes for the history: "Milestone added: 30 Nov 2026 – Award ceremony"</returns>
    private async Task<List<string>> SyncMilestonesAsync(long competitionId, CompetitionFormVm form, DateOnly start, DateOnly end)
    {
        var changes = new List<string>();
        var all = await _db.CompetitionMilestones.Where(m => m.CompetitionId == competitionId).ToListAsync();
        string Label(DateOnly date, string title) => $"{date.ToString(ChangeDate)} – {title}";

        // Fixed dates
        var today = DateTimeHelper.Today;
        var hidden = CompetitionSchedule.Of(all).IsHidden(today);
        foreach (var f in CheckFixedDates(form, start, end))
        {
            var stored = all.FirstOrDefault(m => m.Type == f.Type);
            if (f.Type == MilestoneType.ANNOUNCED && f.Date > today && !hidden)
            {
                throw new BusinessException(AlreadyPublicMessage, f.Field);
            }
            if (f.Type == MilestoneType.GRADING_START && f.Date > today && f.Date != stored?.Date
                && await _db.JudgeEvaluations.AnyAsync(e => e.Submission.CompetitionId == competitionId))
            {
                throw new BusinessException(GradingStartedMessage, f.Field);
            }
            var title = CompetitionSchedule.Label(f.Type);
            if (stored == null)
            {
                _db.CompetitionMilestones.Add(new CompetitionMilestone { CompetitionId = competitionId, Type = f.Type, Date = f.Date, Title = title });
                changes.Add($"Milestone added: {Label(f.Date, title)}");
            }
            else if (stored.Date != f.Date)
            {
                changes.Add($"Milestone changed: {Label(stored.Date, title)} → {Label(f.Date, title)}");
                stored.Date = f.Date;
            }
        }

        // Own milestones
        var rows = form.Milestones;
        var existing = all.Where(m => m.Type == MilestoneType.OTHER).ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id != 0 && existing.All(m => m.Id != rows[i].Id))
            {
                throw new BusinessException("This milestone does not belong to the competition. Reload the page and try again.",
                    MilestoneField(i, nameof(CompetitionMilestoneRowVm.Title)));
            }
        }
        var kept = CheckMilestoneRows(form, start, end);
        var untouched = existing.Count(m => rows.All(r => r.Id != m.Id));
        if (kept.Count + untouched > MaxMilestones)
        {
            throw new BusinessException(TooManyMilestonesMessage, MilestoneField(kept[^1].Index, nameof(CompetitionMilestoneRowVm.Title)));
        }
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
                    CompetitionId = competitionId, Date = row.Date, Title = row.Title, Content = row.Content, SortOrder = row.Index,
                });
                changes.Add($"Milestone added: {Label(row.Date, row.Title)}");
                continue;
            }
            var m = existing.Single(x => x.Id == row.Id);
            var before = Label(m.Date, m.Title);
            var after = Label(row.Date, row.Title);
            if (before != after)
            {
                changes.Add($"Milestone changed: {before} → {after}");
            }
            else if (m.Content != row.Content)
            {
                changes.Add($"Milestone changed: {after} (description)");
            }
            m.Date = row.Date;
            m.Title = row.Title;
            m.Content = row.Content;
            m.SortOrder = row.Index;
        }
        return changes;
    }
}
