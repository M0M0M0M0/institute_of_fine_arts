using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Writes the date-based statuses into the database (task BE2-05, CN37, BR-07, BR-42).
/// The application always calculates statuses with <see cref="CompetitionStatusResolver"/>, so this job only keeps
/// the stored column in line for reports, SQL queries and lists that filter on it. It also moves the entries whose
/// exhibition has moved on: accepted paintings of a finished exhibition become UNSOLD, and proposals still pending when
/// their exhibition starts become WITHDRAWN (nobody can accept them any more, BR-42) and their students
/// are told.
/// </summary>
public class StatusSyncService : IStatusSyncService
{
    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Logs the number of changed rows.</summary>
    private readonly ILogger<StatusSyncService> _logger;

    /// <summary>Tells the students whose pending proposals expired (optional in unit tests).</summary>
    private readonly INotificationService? _notifications;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public StatusSyncService(AppDbContext db, ILogger<StatusSyncService> logger, INotificationService? notifications = null)
    {
        _db = db;
        _logger = logger;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public async Task<StatusSyncResult> SyncAsync(DateTime? now = null, CancellationToken cancellationToken = default)
    {
        var moment = now ?? DateTimeHelper.Now;
        var day = DateOnly.FromDateTime(moment);

        // Competitions: GRADED is set by staff when publishing results and is never changed here
        var competitionsChanged = 0;
        var competitions = await _db.Competitions
            .Where(c => c.Status != CompetitionStatus.GRADED)
            .ToListAsync(cancellationToken);
        foreach (var competition in competitions)
        {
            var status = CompetitionStatusResolver.Resolve(competition, moment);
            if (competition.Status != status)
            {
                competition.Status = status;
                competitionsChanged++;
            }
        }

        // Exhibitions: the status follows the dates only
        var exhibitionsChanged = 0;
        var exhibitions = await _db.Exhibitions.ToListAsync(cancellationToken);
        foreach (var exhibition in exhibitions)
        {
            var status = CompetitionStatusResolver.Resolve(exhibition, day);
            if (exhibition.Status != status)
            {
                exhibition.Status = status;
                exhibitionsChanged++;
            }
        }

        // Entries of finished exhibitions: accepted artworks for sale that were not sold become UNSOLD (a painting shown
        // only stays ACCEPTED: it was shown as agreed, BR-55)
        var finishedIds = exhibitions.Where(x => x.Status == ExhibitionStatus.FINISHED).Select(x => x.Id).ToList();
        var entries = await _db.ExhibitionEntries
            .Where(e => finishedIds.Contains(e.ExhibitionId) && e.Status == EntryStatus.ACCEPTED && e.AskingPrice != null)
            .ToListAsync(cancellationToken);
        foreach (var entry in entries)
        {
            entry.Status = EntryStatus.UNSOLD;
        }

        // Proposals still pending once their exhibition has started can no longer be accepted (BR-42): they are withdrawn
        // so the painting is free again. Never UNSOLD: they were never exhibited.
        var startedIds = exhibitions.Where(x => x.Status is ExhibitionStatus.ONGOING or ExhibitionStatus.FINISHED).Select(x => x.Id).ToList();
        var expired = await _db.ExhibitionEntries
            .Where(e => startedIds.Contains(e.ExhibitionId) && e.Status == EntryStatus.PENDING)
            .ToListAsync(cancellationToken);
        var withdrawn = ExhibitionEntryRules.Withdraw(expired, ExhibitionEntryRules.NotReviewedReason);

        // One SaveChanges (one transaction) for the whole run; nothing is written when nothing changed
        var result = new StatusSyncResult(competitionsChanged, exhibitionsChanged, entries.Count, withdrawn.Count);
        if (result.Total > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (_notifications != null && withdrawn.Count > 0)
        {
            await _notifications.EntriesWithdrawnAsync(withdrawn);
        }

        _logger.LogInformation(
            "Status sync on {Day}: {Competitions} competition(s), {Exhibitions} exhibition(s), {Entries} entry(ies) set to UNSOLD, {Withdrawn} pending proposal(s) withdrawn",
            day.ToString("dd MMM yyyy"), result.Competitions, result.Exhibitions, result.EntriesUnsold, result.EntriesWithdrawn);
        return result;
    }
}
