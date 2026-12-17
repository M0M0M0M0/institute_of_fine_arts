using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// The exhibition pool (BR-55, decided 14/12/2026). A student sets, per painting, NONE (the default: the staff must
/// invite, BR-51), DISPLAY (the staff may show it, not for sale) or SALE (shown and sold at the student's price). The
/// staff browse the pool of an upcoming exhibition and add paintings at once: ACCEPTED, no answer needed. The rules of
/// any entry still apply (BR-40 graded and not disqualified, BR-42 upcoming exhibition, BR-43 not sold, not twice, not
/// accepted at the same time elsewhere).
/// </summary>
public class ExhibitionOfferService : IExhibitionOfferService
{
    /// <summary>Paintings per page (student list and staff pool).</summary>
    public const int PageSize = 20;

    /// <summary>At most this many paintings are added at once (like invitations, BR-51).</summary>
    public const int MaxAdded = 50;

    /// <summary>Too many paintings chosen.</summary>
    public const string TooManyMessage = "At most 50 paintings can be added at once";

    /// <summary>None of the chosen paintings could still be added.</summary>
    public const string NoneAddedMessage = "None of the chosen paintings can be added any more. Please choose again.";

    /// <summary>Note stored on an entry added from the pool.</summary>
    public const string EntryNote = "Added from the student's exhibition offer.";

    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ILogger<ExhibitionOfferService> _logger;

    /// <summary>Receives the services through Dependency Injection.</summary>
    public ExhibitionOfferService(AppDbContext db, INotificationService notifications, ILogger<ExhibitionOfferService> logger)
    {
        _db = db;
        _notifications = notifications;
        _logger = logger;
    }

    // ------------------------------------------------------------------ student

    /// <inheritdoc />
    public async Task<PagedResult<MyOfferRowVm>> GetMineAsync(long studentProfileId, int page = 1)
    {
        var rows = _db.Submissions.AsNoTracking().WhereEligible(null)
            .Where(s => s.StudentId == studentProfileId)
            .OrderByDescending(s => s.Competition.EndDate).ThenBy(s => s.Title).ThenBy(s => s.Id)
            .Select(s => new MyOfferRowVm(s.Id, s.Title, s.Competition.Title, s.Evaluation!.Rating, s.Evaluation!.TotalScore,
                s.ThumbnailPath != null, s.ExhibitionOffer, s.OfferPrice));
        var found = await PagedResult<MyOfferRowVm>.CreateAsync(rows, page, PageSize);
        return new PagedResult<MyOfferRowVm>
        {
            Items = found.Items.Select(r => r with { Score = Round(r.Score) }).ToList(),
            Page = found.Page, PageSize = found.PageSize, TotalCount = found.TotalCount,
        };
    }

    /// <inheritdoc />
    public async Task SaveAsync(OfferFormVm form, long studentProfileId)
    {
        var submission = await _db.Submissions.WhereEligible(null)
            .FirstOrDefaultAsync(s => s.Id == form.SubmissionId && s.StudentId == studentProfileId)
            ?? throw new NotFoundException($"Painting {form.SubmissionId} cannot be offered.");
        if (!Enum.IsDefined(form.Offer))
        {
            throw new BusinessException(OfferFormVm.ChoiceMessage, nameof(OfferFormVm.Offer));
        }
        var price = form.Offer == ExhibitionOffer.SALE
            ? ExhibitionEntryRules.CheckAmount(form.OfferPrice, nameof(OfferFormVm.OfferPrice),
                ExhibitionEntryRules.PriceRequiredMessage, ExhibitionEntryRules.PriceMessage)
            : (decimal?)null;

        // Applies to the exhibitions the staff add it to from now on; entries already made keep their price
        submission.ExhibitionOffer = form.Offer;
        submission.OfferPrice = price;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Painting {SubmissionId}: exhibition offer {Offer} {Price} set by student {StudentId}",
            submission.Id, form.Offer, price, studentProfileId);
    }

    // ------------------------------------------------------------------ staff

    /// <summary>
    /// Pooled paintings that can still go to the exhibition: offered, student can sign in, possible there (BR-40, BR-43)
    /// and no open invitation to it (that one is answered by the student).
    /// </summary>
    private IQueryable<Submission> Pool(Exhibition exhibition)
    {
        var today = DateTimeHelper.Today;
        return _db.Submissions.AsNoTracking().WhereEligible(exhibition)
            .Where(s => s.ExhibitionOffer != ExhibitionOffer.NONE && s.Student.Account.Active
                        && !_db.ExhibitionInvitations.Any(i => i.SubmissionId == s.Id && i.ExhibitionId == exhibition.Id
                                                               && i.Status == InvitationStatus.PENDING && i.RespondBy >= today));
    }

    /// <inheritdoc />
    public async Task<PoolFormVm> GetPoolAsync(long exhibitionId, InvitationCandidateFilter? filter = null, int page = 1)
    {
        filter ??= new InvitationCandidateFilter();
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, exhibitionId);
        var query = Pool(exhibition);
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var keyword = filter.Q.Trim();
            query = query.Where(s => s.Title.Contains(keyword) || s.Student.Account.FullName.Contains(keyword)
                                     || s.Student.StudentCode.Contains(keyword) || s.Competition.Title.Contains(keyword));
        }
        if (!string.IsNullOrWhiteSpace(filter.Painting))
        {
            var title = filter.Painting.Trim();
            query = query.Where(s => s.Title.Contains(title));
        }
        if (!string.IsNullOrWhiteSpace(filter.Student))
        {
            var student = filter.Student.Trim();
            query = query.Where(s => s.Student.Account.FullName.Contains(student) || s.Student.StudentCode.Contains(student));
        }
        var competitions = await query
            .Select(s => new { s.CompetitionId, s.Competition.Title, s.Competition.EndDate }).Distinct()
            .OrderByDescending(c => c.EndDate).ThenBy(c => c.Title)
            .Select(c => new InvitationCompetitionOption(c.CompetitionId, c.Title))
            .ToListAsync();
        if (filter.CompetitionId is { } competitionId)
        {
            query = query.Where(s => s.CompetitionId == competitionId);
        }
        var rows = query
            // The jury's score leads, like the invitation form
            .OrderBy(s => s.Evaluation!.TotalScore == null ? 1 : 0).ThenByDescending(s => s.Evaluation!.TotalScore)
            .ThenBy(s => s.Title).ThenBy(s => s.Id)
            .Select(s => new PoolCandidateVm(s.Id, s.Title, s.Student.Account.FullName, s.Student.StudentCode, s.Competition.Title,
                s.Evaluation!.Rating, s.ThumbnailPath != null, s.Evaluation!.TotalScore, s.ExhibitionOffer, s.OfferPrice));
        var found = await PagedResult<PoolCandidateVm>.CreateAsync(rows, page, PageSize);
        return new PoolFormVm
        {
            ExhibitionId = exhibition.Id, ExhibitionName = exhibition.Name, StartDate = exhibition.StartDate, EndDate = exhibition.EndDate,
            Painting = filter.Painting, Student = filter.Student, CompetitionId = filter.CompetitionId, Competitions = competitions,
            Page = found.Page,
            Candidates = new PagedResult<PoolCandidateVm>
            {
                Items = found.Items.Select(r => r with { Score = Round(r.Score) }).ToList(),
                Page = found.Page, PageSize = found.PageSize, TotalCount = found.TotalCount,
            },
        };
    }

    /// <inheritdoc />
    public async Task<int> AddAsync(long exhibitionId, IReadOnlyCollection<long> submissionIds, long staffProfileId, long accountId)
    {
        var ids = submissionIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            throw new BusinessException(PoolFormVm.SelectMessage, nameof(PoolFormVm.SubmissionIds));
        }
        if (ids.Count > MaxAdded)
        {
            throw new BusinessException(TooManyMessage, nameof(PoolFormVm.SubmissionIds));
        }
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, exhibitionId);

        var added = new List<long>();
        var withdrawn = new List<long>();
        foreach (var submissionId in ids)
        {
            // One painting at a time, locked: an acceptance or a sale elsewhere at the same moment waits (BR-43)
            await using var transaction = await SubmissionWriteLock.BeginAsync(_db, submissionId);
            var submission = await Pool(exhibition).Include(s => s.Competition).Include(s => s.Evaluation)
                .FirstOrDefaultAsync(s => s.Id == submissionId);
            if (submission == null)
            {
                continue; // not offered any more, sold, sent there meanwhile…
            }
            try
            {
                await ExhibitionEntryRules.EnsureCanSendAsync(_db, submission, exhibition, nameof(PoolFormVm.SubmissionIds));
            }
            catch (BusinessException)
            {
                continue;
            }
            var entry = new ExhibitionEntry
            {
                ExhibitionId = exhibition.Id, SubmissionId = submission.Id, Status = EntryStatus.ACCEPTED,
                AskingPrice = submission.ExhibitionOffer == ExhibitionOffer.SALE ? submission.OfferPrice : null,
                ProposedBy = accountId, ReviewedBy = staffProfileId, Notes = EntryNote,
            };
            _db.ExhibitionEntries.Add(entry);
            await _db.SaveChangesAsync();
            withdrawn.AddRange(await ExhibitionEntryRules.WithdrawOverlappingProposalsAsync(_db, submission.Id, entry.Id, exhibition));
            await _db.SaveChangesAsync();
            await CompetitionWriteLock.CommitAsync(transaction);
            _db.ChangeTracker.Clear();
            added.Add(entry.Id);
        }
        if (added.Count == 0)
        {
            throw new BusinessException(NoneAddedMessage, nameof(PoolFormVm.SubmissionIds));
        }

        _logger.LogInformation("{Count} painting(s) added from the pool to exhibition {ExhibitionId} by staff {StaffId}",
            added.Count, exhibition.Id, staffProfileId);
        foreach (var entryId in added)
        {
            await _notifications.EntryAddedAsync(entryId);
        }
        await _notifications.EntriesWithdrawnAsync(withdrawn);
        return added.Count;
    }

    /// <summary>Scores are shown with 2 decimals, rounded once from the stored average (BR-28).</summary>
    private static decimal? Round(decimal? score) => score is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : null;
}
