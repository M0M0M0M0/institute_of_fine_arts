using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.ExhibitionEntries;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Exhibition entries managed by staff (tasks BE1-12, BE1-13; F-M09-05, 06, 08, 09; UC-07 steps 3–5). Every change
/// follows the state diagram §4.7c and is checked here at the moment of the request:
/// PENDING → ACCEPTED (only before the exhibition starts, BR-42, and not where the painting is already accepted at the
/// same time, BR-43) or REJECTED (reason required, any time); staff direct create → ACCEPTED with the student's price
/// and a note about its source (BR-41); ACCEPTED → SOLD (price &gt; 0, date within the exhibition and not in the future,
/// customer – BR-44) or UNSOLD (only after the exhibition has finished, the same rule StatusSyncService applies every
/// night); UNSOLD → SOLD (a late entry of a sale made during the exhibition, BR-44); SOLD → paid to the student (full
/// sale price, date ≥ sale date – BR-45).
/// Since review B14 (29/11/2026): accepting a painting withdraws its other pending proposals for exhibitions held at the
/// same time, selling it withdraws every other pending / accepted entry (WITHDRAWN, student told); the administrator
/// may void a sale that has not been paid to the student yet (reason required; SOLD → ACCEPTED or UNSOLD); a payment
/// cannot be undone; SOLD / UNSOLD entries are never deleted; an entry can only be deleted before its exhibition starts,
/// with a reason given to the student. The writes that decide where a painting hangs run under
/// <see cref="SubmissionWriteLock"/>.
/// </summary>
public class ExhibitionEntryService : IExhibitionEntryService
{
    /// <summary>Message when accept / reject is used on an entry that is not PENDING.</summary>
    public const string NotPendingMessage = "Only a pending proposal can be accepted or rejected.";

    /// <summary>Message when a proposal is accepted after the exhibition has started (BR-42).</summary>
    public const string AcceptStartedMessage = "The exhibition has already started; a proposal can only be accepted before the exhibition starts.";

    /// <summary>Message when a sale is recorded for an entry that is not ACCEPTED (or UNSOLD after the exhibition).</summary>
    public const string SellNotAcceptedMessage = "Only an accepted painting can be marked as sold.";

    /// <summary>Message when an UNSOLD painting has since been sold or shown at another exhibition (BR-43).</summary>
    public const string SellMovedOnMessage = "This painting has since been sold or shown at another exhibition, so this sale cannot be recorded.";

    /// <summary>Message when a sale is voided for an entry that is not sold.</summary>
    public const string VoidNotSoldMessage = "Only a sold painting can have its sale voided.";

    /// <summary>Message when a sale already paid to the student is voided (review B14, decided 29/11/2026).</summary>
    public const string VoidPaidMessage = "The sale price has already been paid to the student, so this sale can no longer be voided.";

    /// <summary>Message when a void, delete or cancel reason is missing.</summary>
    public const string ReasonRequiredMessage = "Please give a reason.";

    /// <summary>Message when a reason is longer than the column.</summary>
    public const string ReasonLengthMessage = "The reason must be at most 300 characters";

    /// <summary>Message when "finish" is used before the exhibition has ended.</summary>
    public const string FinishNotEndedMessage = "The exhibition has not finished yet: its end date has not passed.";

    /// <summary>Message when a sale is recorded before the exhibition starts.</summary>
    public const string SellNotStartedMessage = "The exhibition has not started yet, so no sale can be recorded.";

    /// <summary>Message when the sale date is outside the exhibition dates (BR-44).</summary>
    public const string SoldDateRangeMessage = "The sale date must be within the exhibition dates.";

    /// <summary>Message when the sale date is in the future.</summary>
    public const string SoldDateFutureMessage = "The sale date cannot be in the future.";

    /// <summary>Message when the chosen customer does not exist (e.g. deleted meanwhile).</summary>
    public const string CustomerNotFoundMessage = "The selected customer no longer exists. Please choose another customer.";

    /// <summary>Message when UNSOLD is set for an entry that is not ACCEPTED.</summary>
    public const string UnsoldNotAcceptedMessage = "Only an accepted painting can be marked as unsold.";

    /// <summary>Message when UNSOLD is set before the exhibition has finished.</summary>
    public const string UnsoldNotFinishedMessage = "A painting can only be marked as unsold after the exhibition has finished.";

    /// <summary>Message when the payment is recorded for a painting that is not sold (US-13 AC4, TC-M09-08).</summary>
    public const string NotSoldMessage = "Not sold yet: payment to the student can only be recorded for a sold painting.";

    /// <summary>Message when the payment was already recorded.</summary>
    public const string AlreadyPaidMessage = "The payment to the student has already been recorded for this painting.";

    /// <summary>Message when the amount differs from the sale price (BR-45: the student receives the whole price).</summary>
    public const string PaidAmountMessage = "The amount paid must be the full sale price: the student receives the whole sale price (no commission).";

    /// <summary>Message when the payment date is before the sale date (BR-45).</summary>
    public const string PaidDateBeforeSaleMessage = "The payment date cannot be before the sale date.";

    /// <summary>Message when the payment date is in the future.</summary>
    public const string PaidDateFutureMessage = "The payment date cannot be in the future.";

    /// <summary>Message when an entry that may not be deleted is deleted (F-M09-09, TC-M09-09).</summary>
    public const string DeleteBlockedMessage = "This entry can no longer be deleted: only entries of an exhibition that has not started yet can be deleted, and sold or unsold paintings are always kept.";

    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Logs every state change.</summary>
    private readonly ILogger<ExhibitionEntryService> _logger;

    /// <summary>Tells the student about review, sale and payment (optional feature M12).</summary>
    private readonly INotificationService _notifications;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ExhibitionEntryService(AppDbContext db, ILogger<ExhibitionEntryService> logger, INotificationService notifications)
    {
        _db = db;
        _logger = logger;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public async Task<PagedResult<EntryListItemVm>> SearchAsync(EntrySearchVm search, int pageSize = 10)
    {
        var query = _db.ExhibitionEntries.AsNoTracking().AsQueryable();

        // Exhibition and status
        if (search.ExhibitionId is { } exhibitionId)
        {
            query = query.Where(e => e.ExhibitionId == exhibitionId);
        }
        if (search.Status is { } status)
        {
            query = query.Where(e => e.Status == status);
        }

        // Paid to the student: "not paid" means sold but still owed to the student (RPT-05)
        if (search.Paid is { } paid)
        {
            query = paid
                ? query.Where(e => e.PaidToStudent)
                : query.Where(e => e.Status == EntryStatus.SOLD && !e.PaidToStudent);
        }

        // Student: part of the full name or the student code
        if (!string.IsNullOrWhiteSpace(search.Student))
        {
            var keyword = search.Student.Trim();
            query = query.Where(e => e.Submission.Student.Account.FullName.Contains(keyword)
                                     || e.Submission.Student.StudentCode.Contains(keyword));
        }

        var rows = query
            .OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
            .Select(e => new EntryListItemVm
            {
                Id = e.Id,
                SubmissionId = e.SubmissionId,
                Title = e.Submission.Title,
                HasThumbnail = e.Submission.ThumbnailPath != null,
                StudentName = e.Submission.Student.Account.FullName,
                StudentCode = e.Submission.Student.StudentCode,
                ExhibitionId = e.ExhibitionId,
                ExhibitionName = e.Exhibition.Name,
                AskingPrice = e.AskingPrice,
                Status = e.Status,
                SoldPrice = e.SoldPrice,
                PaidToStudent = e.PaidToStudent,
                PaidDate = e.PaidDate,
            });
        return await PagedResult<EntryListItemVm>.CreateAsync(rows, search.Page, pageSize);
    }

    /// <inheritdoc />
    public async Task<List<EntryExhibitionOptionVm>> GetExhibitionOptionsAsync()
        => await _db.Exhibitions.AsNoTracking()
            .OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id)
            .Select(x => new EntryExhibitionOptionVm(x.Id, x.Name, x.StartDate, x.EndDate))
            .ToListAsync();

    /// <inheritdoc />
    public async Task<EntryCreateFormVm> GetNewFormAsync(long exhibitionId)
    {
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, exhibitionId);

        // Every student's paintings that may be sent (BR-40, BR-43), BEST first (F-M07-06)
        var candidates = await _db.Submissions.AsNoTracking()
            .WhereEligible(exhibition)
            .OrderBy(s => s.Evaluation!.Rating).ThenByDescending(s => s.Competition.EndDate).ThenBy(s => s.Title)
            .Select(s => new EntryCandidateOptionVm(s.Id, s.Title, s.Student.Account.FullName, s.Student.StudentCode,
                s.Competition.Title, s.Evaluation!.Rating))
            .ToListAsync();
        return new EntryCreateFormVm
        {
            ExhibitionId = exhibition.Id,
            ExhibitionName = exhibition.Name,
            StartDate = exhibition.StartDate,
            EndDate = exhibition.EndDate,
            Candidates = candidates,
        };
    }

    /// <inheritdoc />
    public async Task<long> CreateAsync(EntryCreateFormVm form, long staffProfileId, long accountId)
    {
        // 1. Exhibition still upcoming (BR-42)
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, form.ExhibitionId);

        // 2. Painting: exists, BEST/BETTER of a GRADED competition, not sold, not accepted elsewhere at the same time (BR-40, BR-43)
        if (form.SubmissionId is not { } submissionId)
        {
            throw new BusinessException("Please choose a painting", nameof(EntryCreateFormVm.SubmissionId));
        }
        await using var transaction = await SubmissionWriteLock.BeginAsync(_db, submissionId);
        var submission = await _db.Submissions.AsNoTracking()
            .Include(s => s.Competition)
            .Include(s => s.Evaluation)
            .FirstOrDefaultAsync(s => s.Id == submissionId)
            ?? throw new BusinessException(ExhibitionEntryRules.NotEligibleMessage, nameof(EntryCreateFormVm.SubmissionId));
        await ExhibitionEntryRules.EnsureCanSendAsync(_db, submission, exhibition, nameof(EntryCreateFormVm.SubmissionId));

        // 3. The price is the one the student quoted (BR-41), with a note about where it comes from
        var price = ExhibitionEntryRules.CheckAmount(form.AskingPrice, nameof(EntryCreateFormVm.AskingPrice),
            ExhibitionEntryRules.PriceRequiredMessage, ExhibitionEntryRules.PriceMessage);
        var notes = ExhibitionEntryRules.Clean(form.Notes)
                    ?? throw new BusinessException(EntryCreateFormVm.NotesRequiredMessage, nameof(EntryCreateFormVm.Notes));
        if (notes.Length > 500)
        {
            throw new BusinessException("The note must be at most 500 characters", nameof(EntryCreateFormVm.Notes));
        }

        // 4. Insert: created by staff means accepted at once (state diagram §4.7c)
        var entry = new ExhibitionEntry
        {
            ExhibitionId = exhibition.Id,
            SubmissionId = submission.Id,
            AskingPrice = price,
            Status = EntryStatus.ACCEPTED,
            Notes = notes,
            ProposedBy = accountId,
            ReviewedBy = staffProfileId,
        };
        _db.ExhibitionEntries.Add(entry);
        await _db.SaveChangesAsync();

        // BR-43: its pending proposals for exhibitions held at the same time are withdrawn
        var withdrawn = await ExhibitionEntryRules.WithdrawOverlappingProposalsAsync(_db, submission.Id, entry.Id, exhibition);
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);

        _logger.LogInformation("Exhibition entry {EntryId} created by staff {StaffId}: submission {SubmissionId} to exhibition {ExhibitionId} at {Price}; {Withdrawn} overlapping proposal(s) withdrawn",
            entry.Id, staffProfileId, submission.Id, exhibition.Id, price, withdrawn.Count);
        await _notifications.EntryAddedAsync(entry.Id);
        await _notifications.EntriesWithdrawnAsync(withdrawn);
        return entry.Id;
    }

    /// <inheritdoc />
    public async Task<EntryDetailsVm> GetDetailsAsync(long id)
    {
        var vm = await _db.ExhibitionEntries.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EntryDetailsVm
            {
                Id = e.Id,
                Version = RowVersion.Of(e.RowVersion, e.CreatedAt, e.UpdatedAt),
                SubmissionId = e.SubmissionId,
                Title = e.Submission.Title,
                CompetitionTitle = e.Submission.Competition.Title,
                Rating = e.Submission.Evaluation != null ? e.Submission.Evaluation.Rating : null,
                StudentName = e.Submission.Student.Account.FullName,
                StudentCode = e.Submission.Student.StudentCode,
                ExhibitionId = e.ExhibitionId,
                ExhibitionName = e.Exhibition.Name,
                City = e.Exhibition.City,
                StartDate = e.Exhibition.StartDate,
                EndDate = e.Exhibition.EndDate,
                ExhibitionCancelledAt = e.Exhibition.CancelledAt,
                AskingPrice = e.AskingPrice,
                Status = e.Status,
                RejectReason = e.RejectReason,
                Notes = e.Notes,
                ProposedByName = e.ProposedByAccount.FullName,
                ProposedByRole = e.ProposedByAccount.Role,
                ReviewedByName = e.ReviewedByStaff != null ? e.ReviewedByStaff.Account.FullName : null,
                CreatedAt = e.CreatedAt,
                SoldPrice = e.SoldPrice,
                SoldDate = e.SoldDate,
                CustomerName = e.Customer != null ? e.Customer.FullName : null,
                CustomerPhone = e.Customer != null ? e.Customer.Phone : null,
                CustomerEmail = e.Customer != null ? e.Customer.Email : null,
                PaidToStudent = e.PaidToStudent,
                PaidAmount = e.PaidAmount,
                PaidDate = e.PaidDate,
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Exhibition entry {id} was not found.");

        // Allowed actions for today (the same rules as the action methods below)
        var today = DateTimeHelper.Today;
        var exhibitionStatus = CompetitionStatusResolver.ResolveExhibition(vm.StartDate, vm.EndDate, vm.ExhibitionCancelledAt, today);
        vm.ExhibitionStatus = exhibitionStatus;
        vm.CanAccept = vm.Status == EntryStatus.PENDING && exhibitionStatus == ExhibitionStatus.UPCOMING;
        vm.CanReject = vm.Status == EntryStatus.PENDING;
        // A sale can also be entered for an UNSOLD painting (late entry after the status job), unless it has moved on
        vm.CanSell = (vm.Status == EntryStatus.ACCEPTED && exhibitionStatus is ExhibitionStatus.ONGOING or ExhibitionStatus.FINISHED)
                     || (vm.Status == EntryStatus.UNSOLD && !await HasMovedOnAsync(vm.SubmissionId, vm.Id, today));
        vm.CanMarkUnsold = vm.Status == EntryStatus.ACCEPTED && exhibitionStatus == ExhibitionStatus.FINISHED;
        vm.CanPay = vm.Status == EntryStatus.SOLD && !vm.PaidToStudent;
        vm.CanDelete = CanDelete(vm.Status, exhibitionStatus);

        // Default values of the forms: sold price = asking price (BR-44), sale date = today or the last exhibition day,
        // amount paid = sold price (BR-45), payment date = today
        if (vm.CanSell)
        {
            vm.Customers = await _db.Customers.AsNoTracking()
                .OrderBy(c => c.FullName).ThenBy(c => c.Id)
                .Select(c => new EntryCustomerOptionVm(c.Id, c.FullName, c.Phone, c.Email))
                .ToListAsync();
            vm.SoldForm = new SoldFormVm { SoldPrice = vm.AskingPrice, SoldDate = today < vm.EndDate ? today : vm.EndDate };
        }
        if (vm.CanPay)
        {
            vm.PaidForm = new PaidFormVm { PaidAmount = vm.SoldPrice, PaidDate = today };
        }
        return vm;
    }

    /// <inheritdoc />
    public async Task AcceptAsync(long id, long staffProfileId, string? version = null)
    {
        // Lock the painting first (BR-43): another acceptance of it waits, then sees this one
        await using var transaction = await SubmissionWriteLock.BeginAsync(_db, await SubmissionIdAsync(id));
        var entry = await FindAsync(id);
        EnsureStatus(entry, EntryStatus.PENDING, NotPendingMessage);

        // BR-52: the student may have changed the price since the page was opened
        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // BR-42: paintings are only sent to exhibitions that have not started (and are not cancelled)
        ExhibitionEntryRules.EnsureUpcoming(entry.Exhibition, AcceptStartedMessage);

        // BR-43: not sold, not accepted at an exhibition held at the same time
        await ExhibitionEntryRules.EnsureCanAcceptAsync(_db, entry.SubmissionId, entry.Id, entry.Exhibition);

        entry.Status = EntryStatus.ACCEPTED;
        entry.ReviewedBy = staffProfileId;
        var withdrawn = await ExhibitionEntryRules.WithdrawOverlappingProposalsAsync(_db, entry.SubmissionId, entry.Id, entry.Exhibition);
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);
        _logger.LogInformation("Exhibition entry {EntryId} accepted by staff {StaffId}; {Withdrawn} overlapping proposal(s) withdrawn",
            entry.Id, staffProfileId, withdrawn.Count);

        // M12: the student is told in the application
        await _notifications.EntryReviewedAsync(entry.Id);
        await _notifications.EntriesWithdrawnAsync(withdrawn);
    }

    /// <inheritdoc />
    public async Task RejectAsync(long id, RejectFormVm form, long staffProfileId, string? version = null)
    {
        var entry = await FindAsync(id);
        EnsureStatus(entry, EntryStatus.PENDING, NotPendingMessage);

        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // The reason is required (CK_entry_reject) and shown to the student
        var reason = ExhibitionEntryRules.Clean(form.Reason)
                     ?? throw new BusinessException(RejectFormVm.ReasonRequiredMessage, nameof(RejectFormVm.Reason));
        if (reason.Length > 500)
        {
            throw new BusinessException("The reason must be at most 500 characters", nameof(RejectFormVm.Reason));
        }

        entry.Status = EntryStatus.REJECTED;
        entry.RejectReason = reason;
        entry.ReviewedBy = staffProfileId;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition entry {EntryId} rejected by staff {StaffId}", entry.Id, staffProfileId);

        // M12: the student is told in the application, with the reason
        await _notifications.EntryReviewedAsync(entry.Id);
    }

    /// <inheritdoc />
    public async Task MarkSoldAsync(long id, SoldFormVm form, long staffProfileId, string? version = null)
    {
        await using var transaction = await SubmissionWriteLock.BeginAsync(_db, await SubmissionIdAsync(id));
        var entry = await FindAsync(id);

        // ACCEPTED, or UNSOLD: the status job turns accepted paintings into UNSOLD as soon as the exhibition ends,
        // so a sale made on the last day and entered the next morning must still be recordable
        if (entry.Status is not (EntryStatus.ACCEPTED or EntryStatus.UNSOLD))
        {
            throw new BusinessException(SellNotAcceptedMessage);
        }
        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // The painting can only be sold at the exhibition, i.e. once it has started
        var today = DateTimeHelper.Today;
        if (CompetitionStatusResolver.Resolve(entry.Exhibition, today) is ExhibitionStatus.UPCOMING or ExhibitionStatus.CANCELLED)
        {
            throw new BusinessException(SellNotStartedMessage);
        }
        if (await HasMovedOnAsync(entry.SubmissionId, entry.Id, today))
        {
            throw new BusinessException(SellMovedOnMessage);
        }

        // BR-44: sold price > 0 (the real price, may differ from the asking price)
        var price = ExhibitionEntryRules.CheckAmount(form.SoldPrice, nameof(SoldFormVm.SoldPrice),
            SoldFormVm.PriceRequiredMessage, SoldFormVm.PriceMessage);

        // BR-44: sale date within the exhibition dates and not in the future
        if (form.SoldDate is not { } soldDate)
        {
            throw new BusinessException(SoldFormVm.DateRequiredMessage, nameof(SoldFormVm.SoldDate));
        }
        if (soldDate < entry.Exhibition.StartDate || soldDate > entry.Exhibition.EndDate)
        {
            throw new BusinessException(SoldDateRangeMessage, nameof(SoldFormVm.SoldDate));
        }
        if (soldDate > today)
        {
            throw new BusinessException(SoldDateFutureMessage, nameof(SoldFormVm.SoldDate));
        }

        // BR-44, US-13 AC3: a customer is required and must exist
        if (form.CustomerId is not { } customerId)
        {
            throw new BusinessException(SoldFormVm.CustomerRequiredMessage, nameof(SoldFormVm.CustomerId));
        }
        if (!await _db.Customers.AnyAsync(c => c.Id == customerId))
        {
            throw new BusinessException(CustomerNotFoundMessage, nameof(SoldFormVm.CustomerId));
        }

        entry.Status = EntryStatus.SOLD;
        entry.SoldPrice = price;
        entry.SoldDate = soldDate;
        entry.CustomerId = customerId;
        entry.ReviewedBy = staffProfileId;

        // BR-43: a sold painting leaves its other exhibitions
        var withdrawn = await ExhibitionEntryRules.WithdrawAfterSaleAsync(_db, entry.SubmissionId, entry.Id, entry.Exhibition.Name);
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);
        _logger.LogInformation("Exhibition entry {EntryId} sold for {Price} on {Date} to customer {CustomerId}, recorded by staff {StaffId}; {Withdrawn} other entry(ies) withdrawn",
            entry.Id, price, soldDate.ToString("dd MMM yyyy"), customerId, staffProfileId, withdrawn.Count);

        // M12: the student is told (in-app + e-mail; never fails the save)
        await _notifications.EntrySoldAsync(entry.Id);
        await _notifications.EntriesWithdrawnAsync(withdrawn);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> VoidSaleAsync(long id, string? reason, long adminProfileId)
    {
        var text = CheckReason(reason);
        await using var transaction = await SubmissionWriteLock.BeginAsync(_db, await SubmissionIdAsync(id));
        var entry = await _db.ExhibitionEntries
            .Include(e => e.Exhibition)
            .Include(e => e.Customer)
            .FirstOrDefaultAsync(e => e.Id == id)
            ?? throw new NotFoundException($"Exhibition entry {id} was not found.");
        EnsureStatus(entry, EntryStatus.SOLD, VoidNotSoldMessage);
        if (entry.PaidToStudent)
        {
            throw new BusinessException(VoidPaidMessage);
        }

        // Back to where it was before the sale: still on show, or unsold once the exhibition has ended
        var status = CompetitionStatusResolver.Resolve(entry.Exhibition) == ExhibitionStatus.FINISHED
            ? EntryStatus.UNSOLD
            : EntryStatus.ACCEPTED;
        var changes = new List<string>
        {
            $"Sale voided: \"{entry.Exhibition.Name}\", {entry.SoldPrice:0.00} USD on {entry.SoldDate:dd MMM yyyy} to {entry.Customer?.FullName ?? "–"}",
            $"Status: SOLD → {status}",
            $"Reason: {text}",
        };
        entry.Status = status;
        entry.SoldPrice = null;
        entry.SoldDate = null;
        entry.CustomerId = null;
        entry.ReviewedBy = adminProfileId;
        var note = $"Sale voided on {DateTimeHelper.Today:dd MMM yyyy}: {text}";
        entry.Notes = Fit(string.IsNullOrWhiteSpace(entry.Notes) ? note : entry.Notes + " | " + note);
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);
        _logger.LogWarning("Exhibition entry {EntryId}: sale voided by administrator {AdminId}, back to {Status}", entry.Id, adminProfileId, status);

        await _notifications.SaleVoidedAsync(entry.Id, text);
        return changes;
    }

    /// <inheritdoc />
    public async Task<List<VoidableSaleVm>> GetVoidableSalesAsync()
        => await _db.ExhibitionEntries.AsNoTracking()
            .Where(e => e.Status == EntryStatus.SOLD && !e.PaidToStudent)
            .OrderByDescending(e => e.SoldDate).ThenByDescending(e => e.Id)
            .Select(e => new VoidableSaleVm(e.Id, e.Submission.Title, e.Submission.Student.Account.FullName,
                e.Submission.Student.StudentCode, e.Exhibition.Name, e.SoldPrice ?? 0m, e.SoldDate,
                e.Customer != null ? e.Customer.FullName : null))
            .ToListAsync();

    /// <inheritdoc />
    public async Task MarkUnsoldAsync(long id, long staffProfileId, string? version = null)
    {
        var entry = await FindAsync(id);
        EnsureStatus(entry, EntryStatus.ACCEPTED, UnsoldNotAcceptedMessage);
        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // Same rule as StatusSyncService: an accepted painting is unsold only once the exhibition has finished
        if (CompetitionStatusResolver.Resolve(entry.Exhibition) != ExhibitionStatus.FINISHED)
        {
            throw new BusinessException(UnsoldNotFinishedMessage);
        }

        entry.Status = EntryStatus.UNSOLD;
        entry.ReviewedBy = staffProfileId;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition entry {EntryId} marked unsold by staff {StaffId}", entry.Id, staffProfileId);
    }

    /// <inheritdoc />
    public async Task<int> FinishAsync(long exhibitionId, long staffProfileId)
    {
        var exhibition = await _db.Exhibitions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == exhibitionId)
                         ?? throw new NotFoundException($"Exhibition {exhibitionId} was not found.");
        if (CompetitionStatusResolver.Resolve(exhibition) != ExhibitionStatus.FINISHED)
        {
            throw new BusinessException(FinishNotEndedMessage);
        }

        // Review C3: every accepted, unsold painting in one save (not one query and one save per painting)
        var accepted = await _db.ExhibitionEntries
            .Where(e => e.ExhibitionId == exhibitionId && e.Status == EntryStatus.ACCEPTED)
            .ToListAsync();
        foreach (var entry in accepted)
        {
            entry.Status = EntryStatus.UNSOLD;
            entry.ReviewedBy = staffProfileId;
        }
        if (accepted.Count > 0)
        {
            await _db.SaveChangesAsync();
        }
        _logger.LogInformation("Exhibition {ExhibitionId} finished by staff {StaffId}: {Count} painting(s) marked unsold",
            exhibitionId, staffProfileId, accepted.Count);
        return accepted.Count;
    }

    /// <inheritdoc />
    public async Task MarkPaidAsync(long id, PaidFormVm form, long staffProfileId, string? version = null)
    {
        var entry = await FindAsync(id);

        // US-13 AC4, TC-M09-08: only a sold painting can be paid, and only once
        EnsureStatus(entry, EntryStatus.SOLD, NotSoldMessage);
        if (entry.PaidToStudent)
        {
            throw new BusinessException(AlreadyPaidMessage);
        }
        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // BR-45: the whole sale price goes to the student
        var amount = ExhibitionEntryRules.CheckAmount(form.PaidAmount, nameof(PaidFormVm.PaidAmount),
            PaidFormVm.AmountRequiredMessage, PaidFormVm.AmountMessage);
        if (amount != entry.SoldPrice)
        {
            throw new BusinessException(PaidAmountMessage, nameof(PaidFormVm.PaidAmount));
        }

        // BR-45: paid on or after the sale date, not in the future
        if (form.PaidDate is not { } paidDate)
        {
            throw new BusinessException(PaidFormVm.DateRequiredMessage, nameof(PaidFormVm.PaidDate));
        }
        if (entry.SoldDate is { } soldDate && paidDate < soldDate)
        {
            throw new BusinessException(PaidDateBeforeSaleMessage, nameof(PaidFormVm.PaidDate));
        }
        if (paidDate > DateTimeHelper.Today)
        {
            throw new BusinessException(PaidDateFutureMessage, nameof(PaidFormVm.PaidDate));
        }

        entry.PaidToStudent = true;
        entry.PaidAmount = amount;
        entry.PaidDate = paidDate;
        entry.ReviewedBy = staffProfileId;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition entry {EntryId}: {Amount} paid to the student on {Date}, recorded by staff {StaffId}",
            entry.Id, amount, paidDate.ToString("dd MMM yyyy"), staffProfileId);

        // M12: the student is told in the application
        await _notifications.EntryPaidAsync(entry.Id);
    }

    /// <inheritdoc />
    public async Task<long> DeleteAsync(long id, string? reason, string? version = null)
    {
        var entry = await FindAsync(id);
        if (!CanDelete(entry.Status, CompetitionStatusResolver.Resolve(entry.Exhibition)))
        {
            throw new BusinessException(DeleteBlockedMessage);
        }
        RowVersion.EnsureUnchanged(version, entry.RowVersion, entry.CreatedAt, entry.UpdatedAt);

        // Review B14: the student whose painting is taken out is told why
        var text = CheckReason(reason);
        var student = await _db.Submissions.AsNoTracking()
            .Where(s => s.Id == entry.SubmissionId)
            .Select(s => new { s.Title, s.Student.AccountId })
            .FirstAsync();

        _db.ExhibitionEntries.Remove(entry);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Exhibition entry {EntryId} ({Status}) deleted from exhibition {ExhibitionId}: {Reason}",
            entry.Id, entry.Status, entry.ExhibitionId, text);

        if (entry.Status != EntryStatus.REJECTED)
        {
            await _notifications.NotifyAsync([student.AccountId], EntryRemovedTitle,
                $"Your painting \"{student.Title}\" was removed from the exhibition \"{entry.Exhibition.Name}\". Reason: {text}",
                "/student/exhibition-entries", sendEmail: false);
        }
        return entry.ExhibitionId;
    }

    /// <summary>Notification title when staff delete an entry before the exhibition.</summary>
    public const string EntryRemovedTitle = "Painting removed from an exhibition";

    /// <summary>
    /// Delete rule (F-M09-09, TC-M09-09): before the exhibition starts any PENDING / ACCEPTED / REJECTED entry may be
    /// removed; SOLD and UNSOLD entries are history (money, customer) and are never deleted.
    /// </summary>
    private static bool CanDelete(EntryStatus status, ExhibitionStatus exhibitionStatus)
        => status is not (EntryStatus.SOLD or EntryStatus.UNSOLD) && exhibitionStatus == ExhibitionStatus.UPCOMING;

    /// <summary>The painting of an entry (to lock it before reading the entry), or NotFoundException.</summary>
    private async Task<long> SubmissionIdAsync(long entryId)
        => await _db.ExhibitionEntries.AsNoTracking().Where(e => e.Id == entryId).Select(e => (long?)e.SubmissionId).FirstOrDefaultAsync()
           ?? throw new NotFoundException($"Exhibition entry {entryId} was not found.");

    /// <summary>A required reason (void, delete) of at most 300 characters, trimmed.</summary>
    private static string CheckReason(string? reason)
    {
        var text = ExhibitionEntryRules.Clean(reason) ?? throw new BusinessException(ReasonRequiredMessage, "Reason");
        if (text.Length > 300)
        {
            throw new BusinessException(ReasonLengthMessage, "Reason");
        }
        return text;
    }

    /// <summary>Cuts a note to the column length (500).</summary>
    private static string Fit(string text) => text.Length <= 500 ? text : text[..499] + "…";

    /// <summary>Loads a tracked entry with its exhibition or throws NotFoundException.</summary>
    private async Task<ExhibitionEntry> FindAsync(long id)
        => await _db.ExhibitionEntries.Include(e => e.Exhibition).FirstOrDefaultAsync(e => e.Id == id)
           ?? throw new NotFoundException($"Exhibition entry {id} was not found.");

    /// <summary>Throws BusinessException with <paramref name="message"/> when the entry is not in <paramref name="expected"/>.</summary>
    private static void EnsureStatus(ExhibitionEntry entry, EntryStatus expected, string message)
    {
        if (entry.Status != expected)
        {
            throw new BusinessException(message);
        }
    }

    /// <summary>
    /// True when the painting can no longer be sold through this entry (BR-43): it was sold elsewhere, or it is accepted
    /// at another exhibition that has already started (it hangs there now). Pending proposals and acceptances for
    /// exhibitions still to come do not count: a sale withdraws them.
    /// </summary>
    /// <param name="submissionId">Painting</param>
    /// <param name="entryId">The entry to sell</param>
    /// <param name="today">Current date</param>
    private Task<bool> HasMovedOnAsync(long submissionId, long entryId, DateOnly today)
        => _db.ExhibitionEntries.AnyAsync(e => e.SubmissionId == submissionId && e.Id != entryId
            && (e.Status == EntryStatus.SOLD || (e.Status == EntryStatus.ACCEPTED && e.Exhibition.StartDate <= today)));
}
