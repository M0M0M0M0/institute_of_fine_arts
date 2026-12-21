using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Rules shared by the student proposal (StudentExhibitionEntryService) and the staff direct create / review / sale
/// (ExhibitionEntryService), so "which painting may be sent to which exhibition" is decided in one place:
/// BR-40 (graded, not disqualified entry of a GRADED competition), BR-41 (asking price &gt; 0 USD), BR-42 (UPCOMING exhibition only),
/// BR-43 and TC-M09-04 (the same painting is never sent twice to the same exhibition).
/// </summary>
/// <remarks>
/// BR-43: exhibitions are real events, so a painting can only hang in one place at
/// a time. It may be <b>proposed</b> to several exhibitions at once; it may not be sent to an exhibition held at the same
/// time as one where it is already <b>accepted</b>; accepting it withdraws its other pending proposals for exhibitions
/// held at the same time (the others stay); selling it withdraws every other pending or accepted entry; a sold painting
/// is never sent again. "At the same time" = the two date ranges share at least one day. These writes run under
/// <see cref="SubmissionWriteLock"/>.
/// </remarks>
public static class ExhibitionEntryRules
{
    /// <summary>Message when the exhibition has already started or finished (BR-42).</summary>
    public const string NotUpcomingMessage = "Artworks can only be sent to an upcoming exhibition (one that has not started yet).";

    /// <summary>Message when the exhibition was cancelled.</summary>
    public const string CancelledMessage = "This exhibition was cancelled.";

    /// <summary>Message when the painting is not a graded entry of a competition with published results (BR-40, US-13 AC2).</summary>
    public const string NotEligibleMessage = "Only paintings of a competition with published results, and not disqualified, can be sent to an exhibition.";

    /// <summary>Message when the painting was already sent to this exhibition, e.g. rejected before (TC-M09-04).</summary>
    public const string SameExhibitionMessage = "This painting has already been sent to this exhibition.";

    /// <summary>Message when the painting has been sold (BR-43, US-13 AC6).</summary>
    public const string SoldMessage = "This painting has already been sold and cannot be sent to another exhibition.";

    /// <summary>Message when the asking price is missing.</summary>
    public const string PriceRequiredMessage = "Please enter the asking price";

    /// <summary>Message when the asking price is 0 or negative (BR-41, TC-M09-03).</summary>
    public const string PriceMessage = "Asking price must be greater than 0 (USD)";

    /// <summary>Message of an amount that does not fit the column.</summary>
    public const string TooLargeMessage = "This amount is too large.";

    /// <summary>Message when an amount has more than 2 decimal places (column decimal(18,2), BR-47).</summary>
    public const string DecimalsMessage = "Amounts can have at most 2 decimal places";

    /// <summary>Reason stored on proposals still pending when their exhibition starts (StatusSyncService).</summary>
    public const string NotReviewedReason = "The exhibition started before this proposal was reviewed.";

    /// <summary>Largest amount the column decimal(18,2) can hold.</summary>
    public const decimal MaxAmount = 9999999999999999.99m;

    /// <summary>Length of exhibition_entry.reject_reason.</summary>
    private const int ReasonLength = 500;

    /// <summary>
    /// Message when the painting is already accepted at an exhibition held at the same time (BR-43).
    /// </summary>
    /// <param name="name">Name of the other exhibition</param>
    /// <param name="start">Its first day</param>
    /// <param name="end">Its last day</param>
    public static string OverlapMessage(string name, DateOnly start, DateOnly end)
        => $"This painting is already accepted for the exhibition \"{name}\" ({Dates(start, end)}), which is held at the same time.";

    /// <summary>Reason stored on the proposals withdrawn because the painting was accepted elsewhere at the same time.</summary>
    public static string AcceptedElsewhereReason(string name, DateOnly start, DateOnly end)
        => Fit($"Accepted for the exhibition \"{name}\" ({Dates(start, end)}), which is held at the same time.");

    /// <summary>Reason stored on the entries withdrawn because the painting was sold at another exhibition.</summary>
    public static string SoldElsewhereReason(string name) => Fit($"Sold at the exhibition \"{name}\".");

    /// <summary>Reason stored on the entries withdrawn because the published results were changed (BR-40).</summary>
    public static string RatingChangedReason(string competition)
        => Fit($"The results of the competition \"{competition}\" were changed and this painting was disqualified.");

    /// <summary>Reason stored on the entries of a cancelled exhibition.</summary>
    public static string CancelledReason(string reason) => Fit($"The exhibition was cancelled: {reason}");

    /// <summary>
    /// Keeps only the paintings that may be sent to <paramref name="exhibition"/>: graded, not disqualified, in a GRADED
    /// competition (BR-40, any rating: the rating is a title, not a condition), never sold, never sent to this exhibition before (TC-M09-04), and not accepted at an
    /// exhibition held at the same time (BR-43). Without an exhibition only the first two conditions apply.
    /// </summary>
    /// <param name="query">Submissions to filter</param>
    /// <param name="exhibition">Target exhibition (id and dates), or null for "any exhibition"</param>
    public static IQueryable<Submission> WhereEligible(this IQueryable<Submission> query, Exhibition? exhibition)
    {
        query = query.Where(s => s.Competition.Status == CompetitionStatus.GRADED
                                 && s.Evaluation != null
                                 && s.Evaluation.Rating != Rating.DISQUALIFIED
                                 && !s.ExhibitionEntries.Any(e => e.Status == EntryStatus.SOLD));
        if (exhibition == null)
        {
            return query;
        }
        long id = exhibition.Id;
        DateOnly start = exhibition.StartDate, end = exhibition.EndDate;
        return query.Where(s => !s.ExhibitionEntries.Any(e => e.ExhibitionId == id
                                                              || (e.Status == EntryStatus.ACCEPTED
                                                                  && e.Exhibition.StartDate <= end
                                                                  && e.Exhibition.EndDate >= start)));
    }

    /// <summary>Loads the exhibition (NotFoundException when unknown) and checks it has not started and is not cancelled (BR-42).</summary>
    /// <param name="db">Database</param>
    /// <param name="exhibitionId">Exhibition id</param>
    public static async Task<Exhibition> FindUpcomingExhibitionAsync(AppDbContext db, long exhibitionId)
    {
        var exhibition = await db.Exhibitions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == exhibitionId)
                         ?? throw new NotFoundException($"Exhibition {exhibitionId} was not found.");
        EnsureUpcoming(exhibition);
        return exhibition;
    }

    /// <summary>Throws when the exhibition is cancelled or no longer upcoming (the stored status may be stale: calculated from the dates).</summary>
    /// <param name="exhibition">Exhibition</param>
    /// <param name="startedMessage">Message when it has started</param>
    public static void EnsureUpcoming(Exhibition exhibition, string startedMessage = NotUpcomingMessage)
    {
        switch (CompetitionStatusResolver.Resolve(exhibition))
        {
            case ExhibitionStatus.UPCOMING:
                return;
            case ExhibitionStatus.CANCELLED:
                throw new BusinessException(CancelledMessage);
            default:
                throw new BusinessException(startedMessage);
        }
    }

    /// <summary>
    /// Checks one painting against BR-40 and BR-43 at the moment of the request (the dropdown may be out of date). The
    /// submission must be loaded with Competition and Evaluation. Call it under <see cref="SubmissionWriteLock"/>.
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submission">Painting to send</param>
    /// <param name="exhibition">Target exhibition</param>
    /// <param name="field">Form field that gets the message</param>
    public static async Task EnsureCanSendAsync(AppDbContext db, Submission submission, Exhibition exhibition, string field)
    {
        // BR-40: an entry of a competition whose results are published, not disqualified (any rating)
        if (submission.Competition.Status != CompetitionStatus.GRADED
            || submission.Evaluation is null or { Rating: Rating.DISQUALIFIED })
        {
            throw new BusinessException(NotEligibleMessage, field);
        }

        var others = await OtherEntriesAsync(db, submission.Id, null);
        if (others.Any(e => e.Status == EntryStatus.SOLD))
        {
            throw new BusinessException(SoldMessage, field);
        }

        // TC-M09-04: never twice to the same exhibition (a rejected painting may go elsewhere)
        if (others.Any(e => e.ExhibitionId == exhibition.Id))
        {
            throw new BusinessException(SameExhibitionMessage, field);
        }

        // BR-43: not where it is already accepted at the same time
        if (others.FirstOrDefault(e => e.Status == EntryStatus.ACCEPTED && Overlaps(e, exhibition.StartDate, exhibition.EndDate)) is { } busy)
        {
            throw new BusinessException(OverlapMessage(busy.ExhibitionName, busy.StartDate, busy.EndDate), field);
        }
    }

    /// <summary>
    /// Checks that the painting can be accepted for <paramref name="exhibition"/>: still a graded, not disqualified entry
    /// of a competition with published results (BR-40: they may have been reopened since the proposal), not sold, and not accepted at an
    /// exhibition held at the same time (BR-43). Call it under <see cref="SubmissionWriteLock"/>.
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submissionId">Painting</param>
    /// <param name="entryId">The entry being accepted</param>
    /// <param name="exhibition">Its exhibition</param>
    public static async Task EnsureCanAcceptAsync(AppDbContext db, long submissionId, long entryId, Exhibition exhibition)
    {
        if (!await db.Submissions.AnyAsync(s => s.Id == submissionId && s.Competition.Status == CompetitionStatus.GRADED
                                                && s.Evaluation != null
                                                && s.Evaluation.Rating != Rating.DISQUALIFIED))
        {
            throw new BusinessException(NotEligibleMessage);
        }
        var others = await OtherEntriesAsync(db, submissionId, entryId);
        if (others.Any(e => e.Status == EntryStatus.SOLD))
        {
            throw new BusinessException(SoldMessage);
        }
        if (others.FirstOrDefault(e => e.Status == EntryStatus.ACCEPTED && Overlaps(e, exhibition.StartDate, exhibition.EndDate)) is { } busy)
        {
            throw new BusinessException(OverlapMessage(busy.ExhibitionName, busy.StartDate, busy.EndDate));
        }
    }

    /// <summary>
    /// After an acceptance (BR-43): the painting's other PENDING proposals for exhibitions held at the same time become
    /// WITHDRAWN with the reason. Tracked changes; the caller saves. Returns the withdrawn entries' ids (to tell the student).
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submissionId">Painting</param>
    /// <param name="acceptedEntryId">The accepted entry (kept)</param>
    /// <param name="exhibition">Exhibition where it was accepted</param>
    public static async Task<List<long>> WithdrawOverlappingProposalsAsync(AppDbContext db, long submissionId, long acceptedEntryId, Exhibition exhibition)
    {
        DateOnly start = exhibition.StartDate, end = exhibition.EndDate;
        var overlapping = await db.ExhibitionEntries
            .Where(e => e.SubmissionId == submissionId && e.Id != acceptedEntryId && e.Status == EntryStatus.PENDING
                        && e.Exhibition.StartDate <= end && e.Exhibition.EndDate >= start)
            .ToListAsync();
        return Withdraw(overlapping, AcceptedElsewhereReason(exhibition.Name, start, end));
    }

    /// <summary>
    /// After a sale (BR-43): every other PENDING or ACCEPTED entry of the painting becomes WITHDRAWN (a sold painting
    /// leaves the other exhibitions). Tracked changes; the caller saves. Returns the withdrawn entries' ids.
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submissionId">Painting</param>
    /// <param name="soldEntryId">The sold entry</param>
    /// <param name="exhibitionName">Where it was sold</param>
    public static async Task<List<long>> WithdrawAfterSaleAsync(AppDbContext db, long submissionId, long soldEntryId, string exhibitionName)
    {
        var others = await db.ExhibitionEntries
            .Where(e => e.SubmissionId == submissionId && e.Id != soldEntryId
                        && (e.Status == EntryStatus.PENDING || e.Status == EntryStatus.ACCEPTED))
            .ToListAsync();
        return Withdraw(others, SoldElsewhereReason(exhibitionName));
    }

    /// <summary>Sets the entries to WITHDRAWN with <paramref name="reason"/> and returns their ids.</summary>
    /// <param name="entries">Tracked entries</param>
    /// <param name="reason">Reason shown to the student</param>
    public static List<long> Withdraw(IEnumerable<ExhibitionEntry> entries, string reason)
    {
        var ids = new List<long>();
        foreach (var entry in entries)
        {
            entry.Status = EntryStatus.WITHDRAWN;
            entry.RejectReason = Fit(reason);
            ids.Add(entry.Id);
        }
        return ids;
    }

    /// <summary>
    /// Asking price of an entry (BR-41, BR-55): none when the student shows the painting only, otherwise required and
    /// checked like any amount.
    /// </summary>
    /// <param name="notForSale">Shown only, not for sale</param>
    /// <param name="price">Asking price typed</param>
    /// <param name="field">Form field that gets the message</param>
    public static decimal? CheckAskingPrice(bool notForSale, decimal? price, string field)
        => notForSale ? null : CheckAmount(price, field, PriceRequiredMessage, PriceMessage);

    /// <summary>
    /// Checks an amount again on the server (the form attributes can be skipped by a direct request):
    /// required, greater than 0, at most 2 decimals, fits decimal(18,2). Returns the amount.
    /// </summary>
    /// <param name="amount">Amount from the form</param>
    /// <param name="field">Form field that gets the message</param>
    /// <param name="requiredMessage">Message when it is missing</param>
    /// <param name="positiveMessage">Message when it is 0 or negative</param>
    public static decimal CheckAmount(decimal? amount, string field, string requiredMessage, string positiveMessage)
    {
        if (amount is not { } value)
        {
            throw new BusinessException(requiredMessage, field);
        }
        if (value <= 0)
        {
            throw new BusinessException(positiveMessage, field);
        }
        if (value > MaxAmount)
        {
            throw new BusinessException(TooLargeMessage, field);
        }
        if (decimal.Round(value, 2) != value)
        {
            throw new BusinessException(DecimalsMessage, field);
        }
        return value;
    }

    /// <summary>
    /// True when the unique index UX_entry_submission_exhibition (TC-M09-04) stopped the insert, i.e. another request
    /// sent the same painting to the same exhibition at the same moment.
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submissionId">Painting</param>
    /// <param name="exhibitionId">Exhibition</param>
    public static Task<bool> HasEntryAtAsync(AppDbContext db, long submissionId, long exhibitionId)
        => db.ExhibitionEntries.AnyAsync(e => e.SubmissionId == submissionId && e.ExhibitionId == exhibitionId);

    /// <summary>Trims text; blank becomes null.</summary>
    /// <param name="value">Text from the form</param>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>"01 Dec 2026 – 15 Dec 2026".</summary>
    private static string Dates(DateOnly start, DateOnly end) => $"{start:dd MMM yyyy} – {end:dd MMM yyyy}";

    /// <summary>Cuts a reason to the column length.</summary>
    private static string Fit(string reason) => reason.Length <= ReasonLength ? reason : reason[..(ReasonLength - 1)] + "…";

    /// <summary>True when the entry's exhibition shares at least one day with [start, end].</summary>
    private static bool Overlaps(OtherEntry e, DateOnly start, DateOnly end) => e.StartDate <= end && e.EndDate >= start;

    /// <summary>The painting's entries (except <paramref name="exceptEntryId"/>) with their exhibition's name and dates.</summary>
    private static Task<List<OtherEntry>> OtherEntriesAsync(AppDbContext db, long submissionId, long? exceptEntryId)
        => db.ExhibitionEntries.AsNoTracking()
            .Where(e => e.SubmissionId == submissionId && (exceptEntryId == null || e.Id != exceptEntryId))
            .Select(e => new OtherEntry(e.Status, e.ExhibitionId, e.Exhibition.Name, e.Exhibition.StartDate, e.Exhibition.EndDate))
            .ToListAsync();

    /// <summary>Another entry of the same painting.</summary>
    private sealed record OtherEntry(EntryStatus Status, long ExhibitionId, string ExhibitionName, DateOnly StartDate, DateOnly EndDate);
}
