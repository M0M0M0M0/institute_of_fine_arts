using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Awards;
using InstituteOfFineArts.Web.ViewModels.Staff.Submissions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Awards given to submissions (F-M08-02..04, task BE1-11): list, edit and revoke. Awards are given by the ranking when
/// the results are published (CompetitionResultService; BR-30, BR-31), never by hand. Any staff member may change the
/// issued date and the remarks of a given award, also after publishing (BR-32), or revoke it once the results are
/// published, with a reason that is kept in the activity log because the table has no column for it (BR-33).
/// </summary>
public class AwardIssuedService : IAwardIssuedService
{
    /// <summary>Message when the competition is UPCOMING / ONGOING (awards screen of the app).</summary>
    public const string NotClosedMessage = "Awards can only be issued after the competition has closed.";

    /// <summary>BR-33: revoking is for published results only.</summary>
    public const string RevokeOnlyPublishedMessage = "Awards can only be revoked once the results are published. Before that, remove the award: publishing gives the awards from the ranking.";

    /// <summary>Message when someone tries to pick a winner by hand: awards come from the scores.</summary>
    public const string AutomaticAwardsMessage = "Awards are given automatically from the jury's scores when the results are published. Only the date and the remarks of a given award can be changed.";

    /// <summary>Message when the issued date is in the future.</summary>
    public const string FutureDateMessage = "The issued date cannot be in the future.";

    /// <summary>Message when the issued date is not after the end date (entries are evaluated after the deadline).</summary>
    public const string DateBeforeEndMessage = "The issued date must not be before the day the competition closed.";

    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Logs issued / changed / revoked awards (with the revoke reason, BR-33).</summary>
    private readonly ILogger<AwardIssuedService> _logger;

    /// <summary>Tells the winner about the award (optional feature M12).</summary>
    private readonly INotificationService _notifications;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public AwardIssuedService(AppDbContext db, ILogger<AwardIssuedService> logger, INotificationService notifications,
        IAuditLogService? audit = null)
    {
        _db = db;
        _logger = logger;
        _notifications = notifications;
        _audit = audit;
    }

    /// <summary>Activity log: keeps the reason of a revoked award (BR-33, BA-07); optional so existing callers still work.</summary>
    private readonly IAuditLogService? _audit;

    /// <inheritdoc />
    public async Task<PagedResult<AwardIssuedListItemVm>> SearchAsync(AwardIssuedSearchVm search, int pageSize = 10)
    {
        // From after To is refused like in the reports (TC-M10-03)
        DateTimeHelper.EnsureValidRange(search.From, search.To, nameof(search.From));

        var query = _db.AwardsIssued.AsNoTracking().AsQueryable();

        // Competition
        if (search.CompetitionId is { } competitionId)
        {
            query = query.Where(a => a.CompetitionAward.CompetitionId == competitionId);
        }

        // Student: part of the full name or the student code
        if (!string.IsNullOrWhiteSpace(search.Student))
        {
            var keyword = search.Student.Trim();
            query = query.Where(a => a.Submission.Student.Account.FullName.Contains(keyword)
                || a.Submission.Student.StudentCode.Contains(keyword));
        }

        // Award: part of the award name
        if (!string.IsNullOrWhiteSpace(search.Award))
        {
            var award = search.Award.Trim();
            query = query.Where(a => a.CompetitionAward.AwardName.Contains(award));
        }

        // Issued date range, both days included (issued_date is a date column, so no time part to handle)
        if (search.From is { } from)
        {
            query = query.Where(a => a.IssuedDate >= from);
        }
        if (search.To is { } to)
        {
            query = query.Where(a => a.IssuedDate <= to);
        }

        // Newest first, then by competition and rank (First Prize before Second Prize)
        var rows = query
            .OrderByDescending(a => a.IssuedDate).ThenBy(a => a.CompetitionAward.CompetitionId)
            .ThenBy(a => a.CompetitionAward.Rank).ThenBy(a => a.Id)
            .Select(a => new AwardIssuedListItemVm
            {
                Id = a.Id,
                CompetitionId = a.CompetitionAward.CompetitionId,
                CompetitionCode = a.CompetitionAward.Competition.Code,
                CompetitionTitle = a.CompetitionAward.Competition.Title,
                AwardName = a.CompetitionAward.AwardName,
                Rank = a.CompetitionAward.Rank,
                PrizeValue = a.CompetitionAward.PrizeValue,
                StudentId = a.Submission.StudentId,
                StudentName = a.Submission.Student.Account.FullName,
                StudentCode = a.Submission.Student.StudentCode,
                SubmissionId = a.SubmissionId,
                SubmissionTitle = a.Submission.Title,
                IssuedDate = a.IssuedDate,
                Remarks = a.Remarks,
                IssuedByName = a.IssuedByStaff.Account.FullName,
            });
        return await PagedResult<AwardIssuedListItemVm>.CreateAsync(rows, search.Page, pageSize);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CompetitionOptionVm>> GetCompetitionOptionsAsync()
    {
        // CLOSED or GRADED (same rule as CompetitionStatusResolver, written as a query)
        var now = DateTimeHelper.Now;
        return await _db.Competitions.AsNoTracking()
            .Where(c => c.Status == CompetitionStatus.GRADED || c.EndDate < now)
            .OrderByDescending(c => c.StartDate).ThenByDescending(c => c.Id)
            .Select(c => new CompetitionOptionVm(c.Id, c.Code, c.Title))
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<AwardIssuedFormVm> GetForEditAsync(long id)
    {
        var issued = await _db.AwardsIssued.AsNoTracking()
            .Include(a => a.CompetitionAward).ThenInclude(a => a.Competition)
            .Include(a => a.Submission).ThenInclude(x => x.Student).ThenInclude(x => x.Account)
            .FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new NotFoundException($"Issued award {id} was not found.");
        return new AwardIssuedFormVm
        {
            Id = issued.Id,
            Version = RowVersion.Of(issued.RowVersion, issued.CreatedAt, issued.UpdatedAt),
            CompetitionId = issued.CompetitionAward.CompetitionId,
            CompetitionTitle = issued.CompetitionAward.Competition.Title,
            CompetitionCode = issued.CompetitionAward.Competition.Code,
            CompetitionStatus = CompetitionStatusResolver.Resolve(issued.CompetitionAward.Competition),
            AwardName = issued.CompetitionAward.AwardName,
            AwardRank = issued.CompetitionAward.Rank,
            PrizeValue = issued.CompetitionAward.PrizeValue,
            EntryTitle = issued.Submission.Title,
            StudentName = issued.Submission.Student.Account.FullName,
            StudentCode = issued.Submission.Student.StudentCode,
            IssuedDate = issued.IssuedDate,
            Remarks = RichText.ToHtml(issued.Remarks),
        };
    }

    /// <inheritdoc />
    public async Task FillDisplayAsync(AwardIssuedFormVm form)
    {
        // Always from the stored award, never from the browser
        var stored = await GetForEditAsync(form.Id);
        form.CompetitionId = stored.CompetitionId;
        form.CompetitionTitle = stored.CompetitionTitle;
        form.CompetitionCode = stored.CompetitionCode;
        form.CompetitionStatus = stored.CompetitionStatus;
        form.AwardName = stored.AwardName;
        form.AwardRank = stored.AwardRank;
        form.PrizeValue = stored.PrizeValue;
        form.EntryTitle = stored.EntryTitle;
        form.StudentName = stored.StudentName;
        form.StudentCode = stored.StudentCode;
    }

    /// <inheritdoc />
    public Task<long> CreateAsync(AwardIssuedFormVm form, long staffProfileId)
        // Winners come from the jury's scores when the results are published (CompetitionResultService)
        => throw new BusinessException(AutomaticAwardsMessage);

    /// <inheritdoc />
    public async Task<long> UpdateAsync(long id, AwardIssuedFormVm form)
    {
        var issued = await _db.AwardsIssued
            .Include(a => a.CompetitionAward).ThenInclude(a => a.Competition)
            .FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new NotFoundException($"Issued award {id} was not found.");
        var competition = issued.CompetitionAward.Competition;
        RowVersion.EnsureUnchanged(form.Version, issued.RowVersion, issued.CreatedAt, issued.UpdatedAt);

        // The winner and the award come from the scores: only the date and the remarks can change
        if ((form.CompetitionAwardId is { } award && award != issued.CompetitionAwardId)
            || (form.SubmissionId is { } entry && entry != issued.SubmissionId))
        {
            throw new BusinessException(AutomaticAwardsMessage);
        }
        if (form.IssuedDate is not { } date)
        {
            throw new BusinessException(AwardIssuedFormVm.IssuedDateRequiredMessage, nameof(AwardIssuedFormVm.IssuedDate));
        }
        if (date > DateTimeHelper.Today)
        {
            throw new BusinessException(FutureDateMessage, nameof(AwardIssuedFormVm.IssuedDate));
        }
        if (date < DateOnly.FromDateTime(competition.EndDate))
        {
            throw new BusinessException(DateBeforeEndMessage, nameof(AwardIssuedFormVm.IssuedDate));
        }
        // Rich text (BR-50): sanitized HTML, the limit counts the text
        var remarks = RichText.CleanChecked(form.Remarks, AwardIssuedFormVm.MaxRemarksLength, nameof(AwardIssuedFormVm.Remarks), AwardIssuedFormVm.RemarksTooLongMessage);

        issued.IssuedDate = date;
        issued.Remarks = remarks;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Issued award {IssuedId} of competition {Code}: date / remarks updated", id, competition.Code);
        return competition.Id;
    }

    /// <inheritdoc />
    public async Task<long> RevokeAsync(long id, string? reason, long staffProfileId)
    {
        var issued = await FindIssuedAsync(id);
        // BR-33: only once the results are published; before that it is a removal (RemoveAsync)
        if (CompetitionStatusResolver.Resolve(issued.CompetitionAward.Competition) != CompetitionStatus.GRADED)
        {
            throw new BusinessException(RevokeOnlyPublishedMessage);
        }

        // BR-33: the reason is required (there is no column for it, so it goes to the log)
        var cleanReason = Clean(reason);
        if (cleanReason == null)
        {
            throw new BusinessException(RevokeAwardVm.ReasonRequiredMessage, nameof(RevokeAwardVm.Reason));
        }
        if (cleanReason.Length > RevokeAwardVm.MaxReasonLength)
        {
            throw new BusinessException(RevokeAwardVm.ReasonTooLongMessage, nameof(RevokeAwardVm.Reason));
        }

        _db.AwardsIssued.Remove(issued);
        await _db.SaveChangesAsync();
        _logger.LogInformation(
            "Award {AwardName} of competition {Code} (issued award {IssuedId}, submission {SubmissionId}) revoked by staff {StaffId}. Reason: {Reason}",
            issued.CompetitionAward.AwardName, issued.CompetitionAward.Competition.Code, id, issued.SubmissionId, staffProfileId, cleanReason);
        // BR-33: the reason must be kept somewhere staff/admin can read it later → activity log, in the competition's
        // and the entry's history (the controllers then skip their own row)
        if (_audit != null)
        {
            await _audit.RecordAsync(AwardRow("AwardRevoked", $"Revoked the award “{issued.CompetitionAward.AwardName}”", issued,
                $"Reason: {cleanReason}"));
        }
        return issued.CompetitionAward.CompetitionId;
    }

    /// <inheritdoc />
    public async Task<long> RemoveAsync(long id, string? reason, long staffProfileId)
    {
        var issued = await FindIssuedAsync(id);
        if (CompetitionStatusResolver.Resolve(issued.CompetitionAward.Competition) == CompetitionStatus.GRADED)
        {
            return await RevokeAsync(id, reason, staffProfileId);
        }

        var cleanReason = Clean(reason);
        if (cleanReason is { Length: > RevokeAwardVm.MaxReasonLength })
        {
            throw new BusinessException(RevokeAwardVm.ReasonTooLongMessage, nameof(RevokeAwardVm.Reason));
        }
        _db.AwardsIssued.Remove(issued);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Award {AwardName} of competition {Code} (issued award {IssuedId}, submission {SubmissionId}) removed before publishing by staff {StaffId}",
            issued.CompetitionAward.AwardName, issued.CompetitionAward.Competition.Code, id, issued.SubmissionId, staffProfileId);
        if (_audit != null)
        {
            await _audit.RecordAsync(AwardRow("AwardRemoved", $"Removed the award “{issued.CompetitionAward.AwardName}” before publishing", issued,
                cleanReason == null ? "Before the results were published" : $"Before the results were published. Reason: {cleanReason}"));
        }
        return issued.CompetitionAward.CompetitionId;
    }

    /// <summary>Activity log row of a removed award, linked to its competition and entry.</summary>
    private static AuditEntry AwardRow(string action, string summary, AwardIssued issued, string details)
        => new()
        {
            Action = action, Category = AuditCategory.AWARD, Entity = "AwardIssued", EntityId = issued.Id,
            Summary = summary, Details = $"Competition {issued.CompetitionAward.Competition.Code}, entry {issued.SubmissionId}. {details}",
            CompetitionId = issued.CompetitionAward.CompetitionId, SubmissionId = issued.SubmissionId,
        };

    /// <summary>An issued award with its award and competition, or 404.</summary>
    private async Task<AwardIssued> FindIssuedAsync(long id)
        => await _db.AwardsIssued
               .Include(a => a.CompetitionAward).ThenInclude(a => a.Competition)
               .FirstOrDefaultAsync(a => a.Id == id)
           ?? throw new NotFoundException($"Issued award {id} was not found.");

    /// <summary>Trims text; blank becomes null.</summary>
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
