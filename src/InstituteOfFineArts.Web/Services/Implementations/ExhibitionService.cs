using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Exhibitions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Exhibition management for the Staff area, read only for Teacher (task BE2-09). The stored status column is
/// refreshed on every save; screens always show the status calculated from the dates (CompetitionStatusResolver).
/// </summary>
/// <remarks>
/// Edit rules (decision of BE2-09, based on BR-42 / BR-44): name, venue, city, organizer and description can always
/// be changed. Dates: start ≤ end; a changed end date cannot be in the past; once artworks have been sent the period
/// must still contain every sale date (BR-44: sold date within the exhibition dates); a FINISHED exhibition with
/// entries keeps its dates (they are history used by the reports); new dates may not make an accepted painting hang at
/// two exhibitions at the same time (BR-43).
/// Cancelling: only before the exhibition starts, with a reason; the exhibition becomes
/// CANCELLED and read only, its pending and accepted paintings become WITHDRAWN and their students are told.
/// </remarks>
public class ExhibitionService : IExhibitionService
{
    /// <summary>Message when an exhibition with entries is deleted (BR-42, US-12 AC2).</summary>
    public const string HasEntriesDeleteMessage = "An exhibition that already has artworks cannot be deleted.";

    /// <summary>Message when the end date is in the past.</summary>
    public const string EndInPastMessage = "The end date cannot be in the past.";

    /// <summary>Message when the dates of a finished exhibition with entries change.</summary>
    public const string DatesLockedMessage = "This exhibition has finished and has artworks, so its dates can no longer be changed.";

    /// <summary>Message when the new period no longer contains a sale date (BR-44).</summary>
    public const string SoldOutsidePeriodMessage = "Some artworks were sold on dates outside the new period. The period must include every sale date.";

    /// <summary>Message when the name, venue or city is blank.</summary>
    public const string TextRequiredMessage = "Please enter the name, venue and city.";

    /// <summary>Message when a date is missing.</summary>
    public const string DatesRequiredMessage = "Please choose the start and end dates.";

    /// <summary>Message when a cancelled exhibition is edited or cancelled again.</summary>
    public const string CancelledMessage = "This exhibition was cancelled and can no longer be changed.";

    /// <summary>Message when an exhibition that has started is cancelled.</summary>
    public const string CancelStartedMessage = "Only an exhibition that has not started yet can be cancelled.";

    /// <summary>Message when the cancel reason is missing.</summary>
    public const string CancelReasonMessage = "Please give the reason for cancelling.";

    /// <summary>Message when new dates make an accepted painting hang at two exhibitions at once (BR-43).</summary>
    public const string DatesOverlapMessage = "Some accepted paintings are also accepted at another exhibition held during the new dates. A painting can only be at one exhibition at a time.";

    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Logs created / changed / deleted exhibitions.</summary>
    private readonly ILogger<ExhibitionService> _logger;

    /// <summary>Tells the students whose paintings are withdrawn by a cancellation (optional in unit tests).</summary>
    private readonly INotificationService? _notifications;

    /// <summary>Notification title when an exhibition with waiting invitations is deleted.</summary>
    public const string InvitationDeletedTitle = "Exhibition invitation withdrawn";

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ExhibitionService(AppDbContext db, ILogger<ExhibitionService> logger, INotificationService? notifications = null)
    {
        _db = db;
        _logger = logger;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public async Task<PagedResult<ExhibitionListItemVm>> SearchAsync(ExhibitionSearchVm search, int pageSize = 10)
    {
        var today = DateTimeHelper.Today;
        var query = Filter(_db.Exhibitions.AsNoTracking(), search, today);

        var ordered = search.Sort switch
        {
            ExhibitionSort.Oldest => query.OrderBy(e => e.StartDate).ThenBy(e => e.Id),
            ExhibitionSort.Name => query.OrderBy(e => e.Name).ThenBy(e => e.Id),
            ExhibitionSort.Artworks => query.OrderByDescending(e => e.Entries.Count).ThenByDescending(e => e.Id),
            _ => query.OrderByDescending(e => e.StartDate).ThenByDescending(e => e.Id),
        };
        var rows = ordered
            .Select(e => new ExhibitionListItemVm
            {
                Id = e.Id,
                Name = e.Name,
                Venue = e.Venue,
                City = e.City,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                CancelledAt = e.CancelledAt,
                EntryCount = e.Entries.Count,
            });

        var page = await PagedResult<ExhibitionListItemVm>.CreateAsync(rows, search.Page, pageSize);

        // Show the status for today, not the possibly stale stored value
        foreach (var item in page.Items)
        {
            item.Status = CompetitionStatusResolver.ResolveExhibition(item.StartDate, item.EndDate, item.CancelledAt, today);
        }
        return page;
    }

    /// <summary>
    /// Applies the name / city / status / date-range filters. Shared with StudentExhibitionService so both lists
    /// filter the same way. The status rule is the one of CompetitionStatusResolver, written as a query for SQL Server.
    /// </summary>
    /// <param name="query">Exhibitions to filter</param>
    /// <param name="search">Filters</param>
    /// <param name="today">Current date</param>
    public static IQueryable<Exhibition> Filter(IQueryable<Exhibition> query, ExhibitionSearchVm search, DateOnly today)
    {
        // Keyword: part of the exhibition name or the venue
        if (!string.IsNullOrWhiteSpace(search.Keyword))
        {
            var keyword = search.Keyword.Trim();
            query = query.Where(e => e.Name.Contains(keyword) || e.Venue.Contains(keyword));
        }

        // City: part of the city / province
        if (!string.IsNullOrWhiteSpace(search.City))
        {
            var city = search.City.Trim();
            query = query.Where(e => e.City.Contains(city));
        }

        // Status calculated from the dates (BR-42)
        query = query.WhereStatus(search.Status, today);

        // Date range: exhibitions whose period overlaps [From, To]
        if (search.From is { } from)
        {
            query = query.Where(e => e.EndDate >= from);
        }
        if (search.To is { } to)
        {
            query = query.Where(e => e.StartDate <= to);
        }
        return query;
    }

    /// <inheritdoc />
    public async Task<ExhibitionDetailsVm> GetDetailsAsync(long id)
    {
        var e = await _db.Exhibitions
            .AsNoTracking()
            .Include(x => x.CreatedByStaff).ThenInclude(s => s.Account)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException($"Exhibition {id} was not found.");

        // Entry counts per status in one grouped query; every status is listed, missing ones as 0
        var counts = await _db.ExhibitionEntries.AsNoTracking()
            .Where(x => x.ExhibitionId == id)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        var soldTotal = await _db.ExhibitionEntries.AsNoTracking()
            .Where(x => x.ExhibitionId == id && x.Status == EntryStatus.SOLD)
            .SumAsync(x => x.SoldPrice ?? 0m);

        return new ExhibitionDetailsVm
        {
            Id = e.Id,
            Name = e.Name,
            Description = e.Description,
            Venue = e.Venue,
            City = e.City,
            Organizer = e.Organizer,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            Status = CompetitionStatusResolver.Resolve(e),
            CancelledAt = e.CancelledAt,
            CancelReason = e.CancelReason,
            CreatedByName = e.CreatedByStaff?.Account?.FullName ?? string.Empty,
            CreatedAt = e.CreatedAt,
            EntryCounts = Enum.GetValues<EntryStatus>()
                .Select(s => new EntryCountVm(s, counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0))
                .ToList(),
            SoldTotal = soldTotal,
        };
    }

    /// <inheritdoc />
    public async Task<ExhibitionFormVm> GetForEditAsync(long id)
    {
        var e = await FindAsync(id);
        var hasEntries = await _db.ExhibitionEntries.AnyAsync(x => x.ExhibitionId == id);
        return new ExhibitionFormVm
        {
            Id = e.Id,
            Version = RowVersion.Of(e.RowVersion, e.CreatedAt, e.UpdatedAt),
            Name = e.Name,
            Description = RichText.ToHtml(e.Description),
            Venue = e.Venue,
            City = e.City,
            Organizer = e.Organizer,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            HasEntries = hasEntries,
            DatesLocked = hasEntries && CompetitionStatusResolver.Resolve(e) == ExhibitionStatus.FINISHED,
        };
    }

    /// <inheritdoc />
    public async Task<long> CreateAsync(ExhibitionFormVm form, long staffProfileId)
    {
        CheckText(form);
        var (start, end) = Dates(form);

        // A new exhibition must still be running on its last day (it is announced to students)
        if (end < DateTimeHelper.Today)
        {
            throw new BusinessException(EndInPastMessage, nameof(ExhibitionFormVm.EndDate));
        }

        var exhibition = new Exhibition
        {
            Name = form.Name.Trim(),
            Description = CleanDescription(form.Description),
            Venue = form.Venue.Trim(),
            City = form.City.Trim(),
            Organizer = Clean(form.Organizer),
            StartDate = start,
            EndDate = end,
            CreatedBy = staffProfileId,
        };
        exhibition.Status = CompetitionStatusResolver.Resolve(exhibition);
        _db.Exhibitions.Add(exhibition);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Exhibition {ExhibitionId} created by staff {StaffId}", exhibition.Id, staffProfileId);
        return exhibition.Id;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> UpdateAsync(long id, ExhibitionFormVm form)
    {
        var e = await FindAsync(id);
        if (e.CancelledAt != null)
        {
            throw new BusinessException(CancelledMessage);
        }
        // BR-52: changed by someone else since the form was opened
        RowVersion.EnsureUnchanged(form.Version, e.RowVersion, e.CreatedAt, e.UpdatedAt);
        CheckText(form);
        var (start, end) = Dates(form);
        var datesChanged = start != e.StartDate || end != e.EndDate;

        if (datesChanged)
        {
            await CheckNewDatesAsync(e, start, end);
        }

        // What changed, for the exhibition's history (audit log)
        var changes = new List<string>();
        void Changed(string field, string? before, string? after)
        {
            if ((before ?? "") != (after ?? ""))
            {
                changes.Add($"{field}: {(string.IsNullOrWhiteSpace(before) ? "–" : before)} → {(string.IsNullOrWhiteSpace(after) ? "–" : after)}");
            }
        }
        Changed("Name", e.Name, form.Name.Trim());
        Changed("Venue", e.Venue, form.Venue.Trim());
        Changed("City", e.City, form.City.Trim());
        Changed("Organizer", e.Organizer, Clean(form.Organizer));
        Changed("Start date", e.StartDate.ToString("dd MMM yyyy"), start.ToString("dd MMM yyyy"));
        Changed("End date", e.EndDate.ToString("dd MMM yyyy"), end.ToString("dd MMM yyyy"));
        if (!RichText.SameContent(e.Description, CleanDescription(form.Description))) changes.Add("Description changed");

        e.Name = form.Name.Trim();
        e.Description = CleanDescription(form.Description);
        e.Venue = form.Venue.Trim();
        e.City = form.City.Trim();
        e.Organizer = Clean(form.Organizer);
        e.StartDate = start;
        e.EndDate = end;
        e.Status = CompetitionStatusResolver.Resolve(e);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition {ExhibitionId} updated", e.Id);
        return changes;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(long id)
    {
        var e = await FindAsync(id);

        // BR-42: only without entries (their sale and payment records must never be lost)
        if (await _db.ExhibitionEntries.AnyAsync(x => x.ExhibitionId == id))
        {
            throw new BusinessException(HasEntriesDeleteMessage);
        }

        // Its invitations go with it (cascade): the students still waiting for an answer are told first (BR-51)
        var waiting = await _db.ExhibitionInvitations.AsNoTracking()
            .Where(i => i.ExhibitionId == id && i.Status == InvitationStatus.PENDING)
            .Select(i => new { i.Submission.Student.AccountId, i.Submission.Title }).ToListAsync();

        _db.Exhibitions.Remove(e);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition {ExhibitionId} ({Name}) deleted", e.Id, e.Name);
        if (_notifications != null)
        {
            foreach (var w in waiting)
            {
                await _notifications.NotifyAsync([w.AccountId], InvitationDeletedTitle,
                    $"The exhibition \"{e.Name}\" was deleted, so the invitation to show your painting \"{w.Title}\" there is withdrawn.",
                    "/student/exhibitions", sendEmail: false);
            }
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> CancelAsync(long id, string? reason, long staffProfileId)
    {
        var text = string.IsNullOrWhiteSpace(reason) ? throw new BusinessException(CancelReasonMessage, "Reason") : reason.Trim();
        if (text.Length > 300)
        {
            throw new BusinessException("The reason must be at most 300 characters", "Reason");
        }

        var e = await FindAsync(id);
        var status = CompetitionStatusResolver.Resolve(e);
        if (status == ExhibitionStatus.CANCELLED)
        {
            throw new BusinessException(CancelledMessage);
        }
        if (status != ExhibitionStatus.UPCOMING)
        {
            throw new BusinessException(CancelStartedMessage);
        }

        // Its pending and accepted paintings leave it; rejected ones keep their rejection
        var active = await _db.ExhibitionEntries
            .Where(x => x.ExhibitionId == id && (x.Status == EntryStatus.PENDING || x.Status == EntryStatus.ACCEPTED))
            .ToListAsync();
        var withdrawn = ExhibitionEntryRules.Withdraw(active, ExhibitionEntryRules.CancelledReason(text));
        // … and nobody can answer an invitation any more (BR-51)
        var invitations = await _db.ExhibitionInvitations.Where(i => i.ExhibitionId == id && i.Status == InvitationStatus.PENDING).ToListAsync();
        invitations.ForEach(i => i.Status = InvitationStatus.WITHDRAWN);
        e.CancelledAt = DateTimeHelper.Now;
        e.CancelReason = text;
        e.Status = ExhibitionStatus.CANCELLED;
        await _db.SaveChangesAsync();
        _logger.LogWarning("Exhibition {ExhibitionId} cancelled by staff {StaffId}: {Count} painting(s) withdrawn", id, staffProfileId, withdrawn.Count);

        if (_notifications != null)
        {
            await _notifications.EntriesWithdrawnAsync(withdrawn);
            await _notifications.InvitationsWithdrawnAsync(invitations.Select(i => i.Id).ToList());
        }
        return [$"Cancelled: {text}", $"{withdrawn.Count} pending or accepted painting(s) withdrawn"];
    }

    /// <summary>Checks changed dates against the end-in-past rule and the existing entries (see the class remarks).</summary>
    private async Task CheckNewDatesAsync(Exhibition e, DateOnly start, DateOnly end)
    {
        var hasEntries = await _db.ExhibitionEntries.AnyAsync(x => x.ExhibitionId == e.Id);

        // Finished with entries: the dates are history (sales, payments, reports)
        if (hasEntries && CompetitionStatusResolver.Resolve(e) == ExhibitionStatus.FINISHED)
        {
            throw new BusinessException(DatesLockedMessage, nameof(ExhibitionFormVm.StartDate));
        }

        // Moving the end into the past would finish the exhibition by mistake
        if (end != e.EndDate && end < DateTimeHelper.Today)
        {
            throw new BusinessException(EndInPastMessage, nameof(ExhibitionFormVm.EndDate));
        }

        // BR-44: every sale date must stay inside the exhibition period
        if (hasEntries && await _db.ExhibitionEntries.AnyAsync(x => x.ExhibitionId == e.Id && x.SoldDate != null
                && (x.SoldDate < start || x.SoldDate > end)))
        {
            throw new BusinessException(SoldOutsidePeriodMessage, nameof(ExhibitionFormVm.StartDate));
        }

        // BR-43: a painting accepted here must not then be accepted elsewhere during the new period
        var exhibitionId = e.Id;
        if (hasEntries && await _db.ExhibitionEntries.AnyAsync(x => x.ExhibitionId == exhibitionId && x.Status == EntryStatus.ACCEPTED
                && x.Submission.ExhibitionEntries.Any(o => o.ExhibitionId != exhibitionId && o.Status == EntryStatus.ACCEPTED
                    && o.Exhibition.StartDate <= end && o.Exhibition.EndDate >= start)))
        {
            throw new BusinessException(DatesOverlapMessage, nameof(ExhibitionFormVm.StartDate));
        }
    }

    /// <summary>Loads a tracked exhibition or throws NotFoundException.</summary>
    private async Task<Exhibition> FindAsync(long id)
        => await _db.Exhibitions.FirstOrDefaultAsync(e => e.Id == id)
           ?? throw new NotFoundException($"Exhibition {id} was not found.");

    /// <summary>Required texts, checked again here so no caller can save a blank name / venue / city.</summary>
    private static void CheckText(ExhibitionFormVm form)
    {
        if (string.IsNullOrWhiteSpace(form.Name) || string.IsNullOrWhiteSpace(form.Venue) || string.IsNullOrWhiteSpace(form.City))
        {
            throw new BusinessException(TextRequiredMessage);
        }
    }

    /// <summary>Both dates from a validated form; checked again here so no caller can skip BR-42 (start ≤ end).</summary>
    private static (DateOnly Start, DateOnly End) Dates(ExhibitionFormVm form)
    {
        if (form.StartDate is not { } start || form.EndDate is not { } end)
        {
            throw new BusinessException(DatesRequiredMessage, nameof(ExhibitionFormVm.StartDate));
        }
        if (end < start)
        {
            throw new BusinessException(ExhibitionFormVm.EndBeforeStartMessage, nameof(ExhibitionFormVm.EndDate));
        }
        return (start, end);
    }

    /// <summary>Trims text; blank becomes null.</summary>
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>The description from the rich text editor (BR-50): sanitized HTML, at most 4000 characters of text.</summary>
    private static string? CleanDescription(string? posted)
        => RichText.CleanChecked(posted, 4000, nameof(ExhibitionFormVm.Description), "Description must be at most 4000 characters",
            allowImages: true);
}
