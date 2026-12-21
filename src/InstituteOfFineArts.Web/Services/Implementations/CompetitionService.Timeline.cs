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
/// results – the system acts on them (CompetitionSchedule). A new or changed date cannot be in the past. Each date
/// may have a time (Helpers/CompetitionTime). Between them the staff may add milestones of their own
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
    public const string AnnouncedAfterStartMessage = "The competition must be announced before submissions open, or at the same time";
    public const string GradingStartMessage = "Grading can only start after submissions close";
    public const string GradingEndMessage = "Grading must end after it starts";
    public const string ResultsMessage = "The results come after grading ends";
    public const string TooSoonMessage = "The earliest date is today";
    public const string PassedMessage = "This time has already passed. Choose a later time, or leave the time empty to start now";
    public const string ClosePassedMessage = "This time has already passed. Submissions must close later than now";
    public const string AlreadyPublicMessage = "The competition is already public, so its announcement cannot be moved to a later time";
    public const string GradingStartedMessage = "Entries have already been graded, so grading cannot start later";

    /// <summary>A valid own milestone: position in the form, id (0 = new) and the cleaned values.</summary>
    private sealed record MilestoneRow(int Index, long Id, DateTime Date, string Title, string? Content);

    /// <summary>A fixed date of the form: its type, value and form field.</summary>
    private sealed record FixedDate(MilestoneType Type, DateTime Date, string Field);

    /// <summary>Error key of one field of an own milestone, e.g. "Milestones[1].Date".</summary>
    private static string MilestoneField(int index, string field) => $"{nameof(CompetitionFormVm.Milestones)}[{index}].{field}";

    /// <summary>Own milestones of the edit form, in date order.</summary>
    private async Task<List<CompetitionMilestoneRowVm>> MilestoneRowsAsync(long competitionId)
        => (await _db.CompetitionMilestones.AsNoTracking()
            .Where(m => m.CompetitionId == competitionId && m.Type == MilestoneType.OTHER)
            .OrderBy(m => m.Date).ThenBy(m => m.SortOrder).ThenBy(m => m.Id)
            .ToListAsync())
            .Select(m => new CompetitionMilestoneRowVm
            {
                Id = m.Id, Date = DateOnly.FromDateTime(m.Date), Time = CompetitionTime.Chosen(m.Date, ends: false), Title = m.Title, Content = m.Content,
            })
            .ToList();

    /// <summary>
    /// Fixed dates of the edit form. A competition made before they were required (or whose results were reopened) lacks
    /// some: the announcement and the start of grading are suggested as they worked until now, the others stay empty.
    /// </summary>
    private async Task FillFixedDatesAsync(CompetitionFormVm form, Competition c)
    {
        var dates = await CurrentDatesAsync(c);
        (form.AnnouncedDate, form.AnnouncedTime) = Split(dates.Announced, ends: false);
        (form.StartDate, form.StartTime) = Split(c.StartDate, ends: false);
        (form.EndDate, form.EndTime) = Split(c.EndDate, ends: true);
        (form.GradingStartDate, form.GradingStartTime) = Split(dates.GradingStart, ends: false);
        (form.GradingEndDate, form.GradingEndTime) = Split(dates.GradingEnd, ends: true);
        (form.ResultsDate, form.ResultsTime) = Split(dates.Results, ends: false);
    }

    /// <summary>A stored moment as the date and time fields of the form; the time stays empty when it is the usual one.</summary>
    private static (DateOnly? Date, TimeOnly? Time) Split(DateTime? moment, bool ends)
        => moment is { } m ? (DateOnly.FromDateTime(m), CompetitionTime.Chosen(m, ends)) : (null, null);

    /// <summary>The stored dates of a competition, with the suggestions for the ones an older competition lacks.</summary>
    private async Task<CompetitionSchedule> CurrentDatesAsync(Competition c)
    {
        var schedule = await CompetitionSchedule.LoadAsync(_db, c.Id);
        var created = c.CreatedAt.Date;
        return schedule with
        {
            Announced = schedule.Announced ?? (created < c.StartDate ? created : c.StartDate),
            GradingStart = schedule.GradingStart ?? c.EndDate.Date.AddDays(1),
        };
    }

    /// <summary>
    /// A beginning (announcement, submissions open, grading starts, results, own milestone) dated today without a time
    /// means "now": it gets the current minute instead of 00:00, so nothing new is dated in the past. A moment that did
    /// not change keeps its stored value.
    /// </summary>
    /// <param name="form">Form data, changed in place</param>
    /// <param name="dates">Stored dates of the competition; null when creating</param>
    /// <param name="storedStart">Stored opening of submissions; null when creating</param>
    /// <param name="own">Dates of its own milestones by id; null when creating</param>
    /// <returns>Puts the times back as they were typed, for a form shown again with an error</returns>
    private static Action PinTodayToNow(CompetitionFormVm form, CompetitionSchedule? dates, DateTime? storedStart,
        IReadOnlyDictionary<long, DateTime>? own)
    {
        var typed = (form.AnnouncedTime, form.StartTime, form.GradingStartTime, form.ResultsTime);
        var typedRows = form.Milestones.Select(r => (Row: r, r.Time)).ToList();
        var now = DateTimeHelper.Now;
        var today = DateOnly.FromDateTime(now);
        var minute = new TimeOnly(now.Hour, now.Minute);
        TimeOnly? Pin(DateOnly? date, TimeOnly? time, DateTime? stored)
            => date == today && time == null && CompetitionTime.From(today, null) != stored ? minute : time;
        form.AnnouncedTime = Pin(form.AnnouncedDate, form.AnnouncedTime, dates?.Announced);
        form.StartTime = Pin(form.StartDate, form.StartTime, storedStart);
        form.GradingStartTime = Pin(form.GradingStartDate, form.GradingStartTime, dates?.GradingStart);
        form.ResultsTime = Pin(form.ResultsDate, form.ResultsTime, dates?.Results);
        foreach (var row in form.Milestones.Where(r => !r.Remove))
        {
            row.Time = Pin(row.Date, row.Time, own != null && own.TryGetValue(row.Id, out var stored) ? stored : null);
        }
        return () =>
        {
            (form.AnnouncedTime, form.StartTime, form.GradingStartTime, form.ResultsTime) = typed;
            typedRows.ForEach(r => r.Row.Time = r.Time);
        };
    }

    /// <summary>
    /// A new closing time of today that has already passed is refused first, with its own message (otherwise an opening "now"
    /// would make it read as "closes before it opens").
    /// </summary>
    /// <param name="form">Form data</param>
    /// <param name="stored">Stored closing time; null when creating</param>
    private static void EnsureCloseNotPassed(CompetitionFormVm form, DateTime? stored)
    {
        if (form.Closes is { } end && end != stored && DateOnly.FromDateTime(end) == DateTimeHelper.Today && end <= DateTimeHelper.Now)
        {
            throw new BusinessException(ClosePassedMessage, nameof(form.EndDate));
        }
    }

    /// <summary>
    /// No moment of the timeline can be chosen in the past: a date before today, or a time of today that has passed.
    /// A moment that did not change is kept as it is, otherwise a running competition could not be edited any more.
    /// </summary>
    /// <param name="form">Form data</param>
    /// <param name="start">Submissions open on the form</param>
    /// <param name="end">Submissions close on the form</param>
    /// <param name="before">The competition as stored and its dates; null when creating</param>
    /// <param name="own">Dates of its own milestones by id; null when creating</param>
    private static void EnsureNotTooSoon(CompetitionFormVm form, DateTime start, DateTime end,
        (Competition Competition, CompetitionSchedule Dates)? before, IReadOnlyDictionary<long, DateTime>? own)
    {
        var now = DateTimeHelper.Now;
        var minute = now.Date.AddHours(now.Hour).AddMinutes(now.Minute);
        void Check(DateTime? date, DateTime? stored, string field)
        {
            if (date is not { } d || d == stored)
            {
                return;
            }
            if (d < now.Date)
            {
                throw new BusinessException(TooSoonMessage, field);
            }
            if (d < minute)
            {
                throw new BusinessException(PassedMessage, field);
            }
        }
        Check(form.Announced, before?.Dates.Announced, nameof(form.AnnouncedDate));
        Check(start, before?.Competition.StartDate, nameof(form.StartDate));
        Check(end, before?.Competition.EndDate, nameof(form.EndDate));
        if (end != before?.Competition.EndDate && end <= now)
        {
            throw new BusinessException(ClosePassedMessage, nameof(form.EndDate));
        }
        Check(form.GradingStarts, before?.Dates.GradingStart, nameof(form.GradingStartDate));
        Check(form.GradingEnds, before?.Dates.GradingEnd, nameof(form.GradingEndDate));
        Check(form.Results, before?.Dates.Results, nameof(form.ResultsDate));
        for (var i = 0; i < form.Milestones.Count; i++)
        {
            var row = form.Milestones[i];
            if (!row.Remove)
            {
                Check(row.Moment, own != null && own.TryGetValue(row.Id, out var stored) ? stored : null, MilestoneField(i, nameof(CompetitionMilestoneRowVm.Date)));
            }
        }
    }

    /// <summary>
    /// The fixed dates of the form: all entered, in order – announced ≤ submissions open &lt; submissions close ≤ grading
    /// starts &lt; grading ends ≤ results.
    /// </summary>
    private static List<FixedDate> CheckFixedDates(CompetitionFormVm form, DateTime start, DateTime end)
    {
        static DateTime Required(DateTime? date, string field, string message) => date ?? throw new BusinessException(message, field);
        static void Ensure(bool ok, string message, string field)
        {
            if (!ok) throw new BusinessException(message, field);
        }
        var announced = Required(form.Announced, nameof(form.AnnouncedDate), CompetitionFormVm.AnnouncedRequiredMessage);
        var gradingStart = Required(form.GradingStarts, nameof(form.GradingStartDate), CompetitionFormVm.GradingStartRequiredMessage);
        var gradingEnd = Required(form.GradingEnds, nameof(form.GradingEndDate), CompetitionFormVm.GradingEndRequiredMessage);
        var results = Required(form.Results, nameof(form.ResultsDate), CompetitionFormVm.ResultsRequiredMessage);

        Ensure(announced <= start, AnnouncedAfterStartMessage, nameof(form.AnnouncedDate));
        Ensure(announced >= start.AddYears(-1), MilestoneDateRangeMessage, nameof(form.AnnouncedDate));
        Ensure(gradingStart >= end, GradingStartMessage, nameof(form.GradingStartDate));
        Ensure(gradingEnd > gradingStart, GradingEndMessage, nameof(form.GradingEndDate));
        Ensure(results >= gradingEnd, ResultsMessage, nameof(form.ResultsDate));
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
    private static List<MilestoneRow> CheckMilestoneRows(CompetitionFormVm form, DateTime start, DateTime end)
    {
        var rows = form.Milestones;
        var result = new List<MilestoneRow>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Remove || row.IsBlank) continue;
            if (row.Moment is not { } date)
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
    private async Task<List<string>> SyncMilestonesAsync(long competitionId, CompetitionFormVm form, DateTime start, DateTime end)
    {
        var changes = new List<string>();
        var all = await _db.CompetitionMilestones.Where(m => m.CompetitionId == competitionId).ToListAsync();
        string Label(DateTime date, string title) => $"{CompetitionTime.Start(date)} – {title}";

        // Fixed dates
        var now = DateTimeHelper.Now;
        var hidden = CompetitionSchedule.Of(all).IsHidden(now);
        foreach (var f in CheckFixedDates(form, start, end))
        {
            var stored = all.FirstOrDefault(m => m.Type == f.Type);
            if (f.Type == MilestoneType.ANNOUNCED && f.Date > now && !hidden)
            {
                throw new BusinessException(AlreadyPublicMessage, f.Field);
            }
            if (f.Type == MilestoneType.GRADING_START && f.Date > now && f.Date != stored?.Date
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
