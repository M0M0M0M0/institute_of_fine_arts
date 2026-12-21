using System.Globalization;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// The dated work of the timeline (BR-29). Each competition is handled on its own: a failure is logged and the others go
/// on. A message is sent once per account, title, link and text; the text holds the date, so a moved date is told again.
/// </summary>
public class ScheduleService : IScheduleService
{
    /// <summary>Title of the reminder to a judge the day before grading ends.</summary>
    public const string GradingReminderTitle = "Grading ends soon";

    /// <summary>Title of the message when grading ended and entries are left.</summary>
    public const string GradingEndedTitle = "Grading ended unfinished";

    /// <summary>Title of the message to the staff when the results are due but cannot be published.</summary>
    public const string ResultsNotReadyTitle = "Results could not be published";

    /// <summary>Title of the message to the staff when everything is graded and equal scores give more awards than planned.</summary>
    public const string TiesTitle = "Equal scores: more awards than planned";

    /// <summary>Longest message; the text is compared with the stored one, so it is cut before it is stored.</summary>
    private const int MaxMessage = 900;

    /// <summary>Something that happened longer ago than this is not told any more (e.g. a server that was off).</summary>
    private const int MaxDaysLate = 7;

    /// <summary>A competition saved just now that was public at once is announced by the form itself.</summary>
    private static readonly TimeSpan JustCreated = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;
    private readonly ICompetitionResultService _results;
    private readonly INotificationService _notifications;
    private readonly ILogger<ScheduleService> _logger;

    /// <summary>Writes the automatic publishing in the competition's history; null in unit tests.</summary>
    private readonly IAuditLogService? _audit;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ScheduleService(AppDbContext db, ICompetitionResultService results, INotificationService notifications,
        ILogger<ScheduleService> logger, IAuditLogService? audit = null)
    {
        _db = db;
        _results = results;
        _notifications = notifications;
        _logger = logger;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<ScheduleResult> RunAsync(DateTime? now = null, CancellationToken cancellationToken = default)
    {
        var moment = now ?? DateTimeHelper.Now;
        var announced = await AnnounceAsync(moment, cancellationToken);
        var reminders = await RemindAsync(moment, cancellationToken);
        // Before publishing, so the staff are told even when the results are due at once
        reminders += await WarnTiesAsync(moment, cancellationToken);
        var (published, notReady) = await PublishAsync(moment, cancellationToken);
        if (announced + reminders + published + notReady > 0)
        {
            _logger.LogInformation("Schedule at {Moment}: {Announced} announced, {Reminders} grading message(s), {Published} published, {NotReady} not ready",
                moment, announced, reminders, published, notReady);
        }
        return new ScheduleResult(announced, reminders, published, notReady);
    }

    /// <summary>Tells the students about the competitions announced by now (not longer ago than a few days), once.</summary>
    private async Task<int> AnnounceAsync(DateTime now, CancellationToken cancellationToken)
    {
        var from = now.AddDays(-MaxDaysLate);
        var created = DateTimeHelper.Now - JustCreated;
        var due = await _db.Competitions.AsNoTracking()
            .Where(c => c.Status != CompetitionStatus.GRADED && c.EndDate >= now
                        && c.Milestones.Any(m => m.Type == MilestoneType.ANNOUNCED && m.Date <= now && m.Date >= from
                                                 && (c.CreatedAt <= created || m.Date > c.CreatedAt)))
            .Select(c => c.Id).ToListAsync(cancellationToken);
        var count = 0;
        foreach (var id in due)
        {
            var link = NotificationService.CompetitionLink(id);
            if (!await _db.Notifications.AnyAsync(n => n.Title == NotificationService.NewCompetitionTitle && n.Link == link, cancellationToken))
            {
                await _notifications.CompetitionCreatedAsync(id);
                count++;
            }
        }
        return count;
    }

    /// <summary>The day before grading ends: the judges with entries left. Once it ended: those judges and the staff.</summary>
    private async Task<int> RemindAsync(DateTime now, CancellationToken cancellationToken)
    {
        DateTime from = now.AddDays(-MaxDaysLate), dayAfterTomorrow = now.Date.AddDays(2);
        var ending = await _db.CompetitionMilestones.AsNoTracking().Include(m => m.Competition)
            .Where(m => m.Type == MilestoneType.GRADING_END && m.Date >= from && m.Date < dayAfterTomorrow && m.Competition.Status != CompetitionStatus.GRADED)
            .ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var m in ending.Where(m => CompetitionStatusResolver.Resolve(m.Competition, now) == CompetitionStatus.CLOSED))
        {
            // Judges who still have to grade at least one entry
            var judges = await _db.CompetitionJudges.AsNoTracking()
                .Where(j => j.CompetitionId == m.CompetitionId && j.Judge.Account.Active
                            && _db.Submissions.Any(s => s.CompetitionId == j.CompetitionId && !s.JudgeEvaluations.Any(e => e.JudgeId == j.JudgeId)))
                .Select(j => j.Judge.AccountId).ToListAsync(cancellationToken);
            if (judges.Count == 0)
            {
                continue;
            }
            var ended = m.Date < now;
            var date = CompetitionTime.End(m.Date);
            var title = m.Competition.Title;
            sent += await NotifyOnceAsync(judges, ended ? GradingEndedTitle : GradingReminderTitle,
                ended ? $"Grading of the competition \"{title}\" ended on {date} and you have not graded every entry. Please contact the staff."
                      : $"Grading of the competition \"{title}\" ends on {date} and you have not graded every entry yet.",
                NotificationService.JuryCompetitionLink(m.CompetitionId), cancellationToken);
            if (ended)
            {
                sent += await NotifyOnceAsync(await StaffAsync(cancellationToken), GradingEndedTitle,
                    $"Grading of the competition \"{title}\" ended on {date} but not every entry is graded. Move \"Grading ends\" to a later time to let the jury finish.",
                    StaffLink(m.CompetitionId), cancellationToken);
            }
        }
        return sent;
    }

    /// <summary>
    /// Every entry graded, not published yet: tells the staff once when equal scores give an award to more winners than
    /// planned (BR-31); told again when the scores or the awards change the numbers.
    /// </summary>
    private async Task<int> WarnTiesAsync(DateTime now, CancellationToken cancellationToken)
    {
        var graded = await _db.Competitions.AsNoTracking().Include(c => c.Milestones)
            .Where(c => c.Status != CompetitionStatus.GRADED && c.EndDate < now && c.Awards.Any()
                        && c.Submissions.Any() && c.Submissions.All(s => s.Evaluation != null))
            .ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var c in graded)
        {
            try
            {
                var warnings = await _results.GetTieWarningsAsync(c.Id, await _results.GetRankingAsync(c.Id));
                if (warnings.Count == 0)
                {
                    continue;
                }
                var due = CompetitionSchedule.Of(c.Milestones).Results;
                var message = $"Every entry of the competition \"{c.Title}\" is graded. {string.Join(" ", warnings)} "
                              + (due is { } date && c.AutoPublish ? $"The results are published automatically on {CompetitionTime.Start(date)}. " : "")
                              + "You can change the quantity of the award before publishing.";
                sent += await NotifyOnceAsync(await StaffAsync(cancellationToken), TiesTitle,
                    message.Length <= MaxMessage ? message : message[..MaxMessage] + "…", StaffLink(c.Id), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Ties of competition {Id} could not be checked", c.Id);
            }
        }
        return sent;
    }

    /// <summary>
    /// Publishes the results that are due, for the competitions that publish by themselves (the staff can untick it);
    /// when that is not possible the staff are told, and it is tried again later.
    /// </summary>
    private async Task<(int Published, int NotReady)> PublishAsync(DateTime now, CancellationToken cancellationToken)
    {
        var due = (await _db.CompetitionMilestones.AsNoTracking().Include(m => m.Competition)
                .Where(m => m.Type == MilestoneType.RESULTS && m.Date <= now && m.Competition.Status != CompetitionStatus.GRADED
                            && m.Competition.AutoPublish)
                .OrderBy(m => m.Date).ToListAsync(cancellationToken))
            .Where(m => CompetitionStatusResolver.Resolve(m.Competition, now) == CompetitionStatus.CLOSED).ToList();
        int published = 0, notReady = 0;
        foreach (var m in due)
        {
            try
            {
                var awards = await _results.PublishAutomaticallyAsync(m.CompetitionId);
                published++;
                if (_audit != null)
                {
                    await _audit.RecordAsync(new AuditEntry
                    {
                        Action = "Schedule/Publish", Category = AuditCategory.COMPETITION, Entity = "Competition",
                        EntityId = m.CompetitionId, CompetitionId = m.CompetitionId,
                        Summary = $"Results of the competition \"{m.Competition.Title}\" published automatically on their date",
                        Details = $"{awards} award(s) given from the ranking.",
                    });
                }
            }
            catch (BusinessException ex)
            {
                // Not every entry graded, no jury…: nothing was saved. The staff are told once (BR-08): the text does not
                // depend on how many entries are left, so a new grade does not send the message again
                _db.ChangeTracker.Clear();
                notReady++;
                _logger.LogInformation("Results of competition {Id} are due but not ready: {Reason}", m.CompetitionId, ex.Message);
                await NotifyOnceAsync(await StaffAsync(cancellationToken), ResultsNotReadyTitle,
                    $"The results of the competition \"{m.Competition.Title}\" were due on {CompetitionTime.Start(m.Date)} "
                    + "but could not be published: the competition has no jury yet, or the jury has not graded every entry. "
                    + "They are published automatically as soon as this is solved, or you can move the date.",
                    StaffLink(m.CompetitionId), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _db.ChangeTracker.Clear();
                _logger.LogError(ex, "Results of competition {Id} could not be published automatically", m.CompetitionId);
            }
        }
        return (published, notReady);
    }

    /// <inheritdoc />
    public async Task<DateTime?> NextMomentAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        var open = _db.Competitions.AsNoTracking().Where(c => c.Status != CompetitionStatus.GRADED);
        DateTime?[] next =
        [
            await open.Where(c => c.StartDate > now).MinAsync(c => (DateTime?)c.StartDate, cancellationToken),
            await open.Where(c => c.EndDate > now).MinAsync(c => (DateTime?)c.EndDate, cancellationToken),
            // A results milestone only matters when the competition publishes by itself
            await open.SelectMany(c => c.Milestones).Where(m => m.Date > now && (m.Type != MilestoneType.RESULTS || m.Competition.AutoPublish))
                .MinAsync(m => (DateTime?)m.Date, cancellationToken),
        ];
        return next.Min();
    }

    /// <summary>Accounts of the active staff.</summary>
    private Task<List<long>> StaffAsync(CancellationToken cancellationToken)
        => _db.Accounts.AsNoTracking().Where(a => a.Role == Role.STAFF && a.Active).Select(a => a.Id).ToListAsync(cancellationToken);

    /// <summary>Staff page of a competition.</summary>
    private static string StaffLink(long competitionId) => NotificationService.StaffCompetitionLink(competitionId);

    /// <summary>Notifies (bell, e-mail, push) the accounts that did not get exactly this message before.</summary>
    private async Task<int> NotifyOnceAsync(IReadOnlyCollection<long> accounts, string title, string message, string link, CancellationToken cancellationToken)
    {
        var told = await _db.Notifications.AsNoTracking()
            .Where(n => accounts.Contains(n.AccountId) && n.Title == title && n.Link == link && n.Message == message)
            .Select(n => n.AccountId).ToListAsync(cancellationToken);
        var left = accounts.Except(told).ToList();
        return left.Count == 0 ? 0 : await _notifications.NotifyAsync(left, title, message, link, sendEmail: true, cancellationToken);
    }
}
