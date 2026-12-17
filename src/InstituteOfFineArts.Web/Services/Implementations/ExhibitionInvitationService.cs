using System.Linq.Expressions;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Data.Configurations;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using InstituteOfFineArts.Web.ViewModels.Common;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Staff invite students to put their paintings in an upcoming exhibition (BR-51): PENDING → ACCEPTED (the student
/// gives a price, an ACCEPTED entry is made at once) or DECLINED; staff may withdraw an open one. Whether a PENDING
/// invitation can still be answered is worked out when it is read (last day to answer, exhibition not started, painting
/// still possible – ExhibitionEntryRules), and checked again when the student answers, with the painting locked.
/// </summary>
public class ExhibitionInvitationService : IExhibitionInvitationService
{
    /// <summary>Paintings listed at once on the form.</summary>
    public const int MaxCandidates = 60;

    /// <summary>Paintings per page of the invitation form.</summary>
    public const int PageSize = 20;

    /// <summary>Paintings invited at once.</summary>
    public const int MaxInvited = 50;

    /// <summary>Last day to answer outside the allowed range.</summary>
    public const string RespondByMessage = "The last day to answer must be today or later and before the exhibition starts";

    /// <summary>None of the chosen paintings can be invited any more.</summary>
    public const string NoneInvitedMessage = "None of the chosen paintings can be invited any more. Please choose again.";

    /// <summary>Too many paintings.</summary>
    public const string TooManyMessage = "At most 50 paintings can be invited at once";

    /// <summary>Answered, withdrawn or expired.</summary>
    public const string NotOpenMessage = "This invitation has already been answered or withdrawn.";

    /// <summary>The painting can no longer go to this exhibition (BR-51).</summary>
    public const string UnavailableMessage = "This painting can no longer be shown at this exhibition, so the invitation cannot be answered.";

    /// <summary>The last day has passed.</summary>
    public const string ExpiredMessage = "The last day to answer this invitation has passed.";

    /// <summary>Message too long.</summary>
    public const string MessageTooLongMessage = "The message must be at most 500 characters";

    /// <summary>Reason too long.</summary>
    public const string ReasonTooLongMessage = "The reason must be at most 300 characters";

    /// <summary>Note on the entry made from an invitation.</summary>
    public const string EntryNote = "Price given by the student when accepting the invitation.";

    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ILogger<ExhibitionInvitationService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ExhibitionInvitationService(AppDbContext db, INotificationService notifications, ILogger<ExhibitionInvitationService> logger)
    {
        _db = db;
        _notifications = notifications;
        _logger = logger;
    }

    // ------------------------------------------------------------------ staff

    /// <inheritdoc />
    public async Task<InviteFormVm> GetNewFormAsync(long exhibitionId, InvitationCandidateFilter? filter = null, int page = 1)
    {
        filter ??= new InvitationCandidateFilter();
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, exhibitionId);
        var found = await PagedResult<InvitationCandidateVm>.CreateAsync(Candidates(exhibition, filter), page, PageSize);
        var competitions = await Invitable(exhibition)
            .Select(s => new { s.CompetitionId, s.Competition.Title, s.Competition.EndDate }).Distinct()
            .OrderByDescending(c => c.EndDate).ThenBy(c => c.Title)
            .Select(c => new InvitationCompetitionOption(c.CompetitionId, c.Title))
            .ToListAsync();
        var today = DateTimeHelper.Today;
        var inAWeek = today.AddDays(7);
        var last = exhibition.StartDate.AddDays(-1);
        return new InviteFormVm
        {
            ExhibitionId = exhibition.Id, ExhibitionName = exhibition.Name, StartDate = exhibition.StartDate, EndDate = exhibition.EndDate,
            Painting = filter.Painting, Student = filter.Student, CompetitionId = filter.CompetitionId, Competitions = competitions,
            Candidates = new PagedResult<InvitationCandidateVm>
            {
                Items = Rounded(found.Items), Page = found.Page, PageSize = found.PageSize, TotalCount = found.TotalCount,
            },
            RespondBy = inAWeek < last ? inAWeek : last,
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InvitationCandidateVm>> GetCandidatesAsync(long exhibitionId, string? q)
        => Rounded(await Candidates(await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, exhibitionId), new InvitationCandidateFilter(Q: q))
            .Take(MaxCandidates).ToListAsync());

    /// <summary>
    /// Paintings that can be invited: possible at the exhibition (BR-40, BR-43), the student can sign in, no open invitation
    /// to it and never refused there.
    /// </summary>
    private IQueryable<Submission> Invitable(Exhibition exhibition)
    {
        var today = DateTimeHelper.Today;
        return _db.Submissions.AsNoTracking().WhereEligible(exhibition)
            // A painting in the pool (BR-55) is added directly: only the others are invited
            .Where(s => s.Student.Account.Active && s.ExhibitionOffer == ExhibitionOffer.NONE
                        && !_db.ExhibitionInvitations.Any(i => i.SubmissionId == s.Id && i.ExhibitionId == exhibition.Id
                                                               && (i.Status == InvitationStatus.DECLINED
                                                                   || (i.Status == InvitationStatus.PENDING && i.RespondBy >= today))));
    }

    /// <summary>The invitable paintings that match the filter, highest jury score first.</summary>
    private IQueryable<InvitationCandidateVm> Candidates(Exhibition exhibition, InvitationCandidateFilter filter)
    {
        var query = Invitable(exhibition);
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
        if (filter.CompetitionId is { } competitionId)
        {
            query = query.Where(s => s.CompetitionId == competitionId);
        }
        return query
            // The score leads (results graded before the jury existed have none: by rating after them)
            .OrderBy(s => s.Evaluation!.TotalScore == null ? 1 : 0).ThenByDescending(s => s.Evaluation!.TotalScore)
            .ThenBy(s => s.Evaluation!.Rating == Rating.BEST ? 0 : 1).ThenBy(s => s.Title).ThenBy(s => s.Id)
            .Select(s => new InvitationCandidateVm(s.Id, s.Title, s.Student.Account.FullName, s.Student.StudentCode, s.Competition.Title,
                s.Evaluation!.Rating, s.ThumbnailPath != null, s.Evaluation!.TotalScore, s.CompetitionId));
    }

    /// <summary>Scores are shown with 2 decimals, rounded once from the stored average (BR-28).</summary>
    private static List<InvitationCandidateVm> Rounded(IEnumerable<InvitationCandidateVm> rows)
        => rows.Select(r => r with { Score = r.Score is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : null }).ToList();

    /// <inheritdoc />
    public async Task<int> InviteAsync(InviteFormVm form, long staffProfileId)
    {
        var exhibition = await ExhibitionEntryRules.FindUpcomingExhibitionAsync(_db, form.ExhibitionId);
        var ids = form.SubmissionIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            throw new BusinessException(InviteFormVm.SelectMessage, nameof(form.SubmissionIds));
        }
        if (ids.Count > MaxInvited)
        {
            throw new BusinessException(TooManyMessage, nameof(form.SubmissionIds));
        }
        var today = DateTimeHelper.Today;
        if (form.RespondBy is not { } respondBy || respondBy < today || respondBy >= exhibition.StartDate)
        {
            throw new BusinessException(RespondByMessage, nameof(form.RespondBy));
        }
        var message = ExhibitionEntryRules.Clean(form.Message);
        if (message?.Length > ExhibitionInvitationConfiguration.MessageMax)
        {
            throw new BusinessException(MessageTooLongMessage, nameof(form.Message));
        }

        var possible = await Invitable(exhibition).Where(s => ids.Contains(s.Id)).Select(s => s.Id).ToListAsync();
        if (possible.Count == 0)
        {
            throw new BusinessException(NoneInvitedMessage, nameof(form.SubmissionIds));
        }
        // Not answered in time: closed, so the painting can be invited again (one open invitation per painting)
        var expired = await _db.ExhibitionInvitations
            .Where(i => i.ExhibitionId == exhibition.Id && possible.Contains(i.SubmissionId) && i.Status == InvitationStatus.PENDING)
            .ToListAsync();
        expired.ForEach(i => i.Status = InvitationStatus.EXPIRED);
        if (expired.Count > 0)
        {
            await _db.SaveChangesAsync();
        }
        var invitations = possible.Select(id => new ExhibitionInvitation
        {
            ExhibitionId = exhibition.Id, SubmissionId = id, InvitedBy = staffProfileId, Message = message, RespondBy = respondBy,
        }).ToList();
        _db.ExhibitionInvitations.AddRange(invitations);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Another staff member invited one of them at the same moment (unique index): nothing was saved
            throw new BusinessException(NoneInvitedMessage, nameof(form.SubmissionIds));
        }
        _logger.LogInformation("{Count} painting(s) invited to exhibition {ExhibitionId} by staff {StaffId}", invitations.Count, exhibition.Id, staffProfileId);
        await _notifications.InvitedAsync(invitations.Select(i => i.Id).ToList());
        return invitations.Count;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InvitationVm>> GetForExhibitionAsync(long exhibitionId)
        => await ReadAsync(_db.ExhibitionInvitations.Where(i => i.ExhibitionId == exhibitionId));

    /// <inheritdoc />
    public async Task<long> WithdrawAsync(long id)
    {
        var invitation = await _db.ExhibitionInvitations.FirstOrDefaultAsync(i => i.Id == id)
                         ?? throw new NotFoundException($"Invitation {id} was not found.");
        if (invitation.Status != InvitationStatus.PENDING)
        {
            throw new BusinessException(NotOpenMessage);
        }
        invitation.Status = InvitationStatus.WITHDRAWN;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Invitation {InvitationId} withdrawn", id);
        await _notifications.InvitationsWithdrawnAsync([id]);
        return invitation.ExhibitionId;
    }

    // ------------------------------------------------------------------ student

    /// <inheritdoc />
    public async Task<IReadOnlyList<InvitationVm>> GetMineAsync(long studentProfileId)
        => (await ReadAsync(_db.ExhibitionInvitations.Where(i => i.Submission.StudentId == studentProfileId)))
            .OrderBy(i => i.State == InvitationState.OPEN ? 0 : 1)
            .ThenBy(i => i.State == InvitationState.OPEN ? i.RespondBy : DateOnly.MinValue)
            .ToList();

    /// <inheritdoc />
    public async Task<InvitationVm> GetMineAsync(long id, long studentProfileId)
        => (await ReadAsync(_db.ExhibitionInvitations.Where(i => i.Id == id && i.Submission.StudentId == studentProfileId))).FirstOrDefault()
           ?? throw new NotFoundException($"Invitation {id} was not found.");

    /// <inheritdoc />
    public async Task<long> AcceptAsync(long id, decimal? askingPrice, long studentProfileId, long accountId, bool notForSale = false)
    {
        var submissionId = await _db.ExhibitionInvitations.AsNoTracking()
            .Where(i => i.Id == id && i.Submission.StudentId == studentProfileId).Select(i => (long?)i.SubmissionId).FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Invitation {id} was not found.");
        // The painting locked: an acceptance or a sale elsewhere at the same moment waits (BR-43), a second click too
        await using var transaction = await SubmissionWriteLock.BeginAsync(_db, submissionId);
        var invitation = await OpenAsync(id, studentProfileId);
        ExhibitionEntryRules.EnsureUpcoming(invitation.Exhibition);
        var submission = await _db.Submissions.AsNoTracking().Include(s => s.Competition).Include(s => s.Evaluation)
            .FirstAsync(s => s.Id == submissionId);
        await ExhibitionEntryRules.EnsureCanSendAsync(_db, submission, invitation.Exhibition, string.Empty);
        var price = ExhibitionEntryRules.CheckAskingPrice(notForSale, askingPrice, nameof(AcceptInvitationVm.AskingPrice));

        var entry = new ExhibitionEntry
        {
            ExhibitionId = invitation.ExhibitionId, SubmissionId = submissionId, AskingPrice = price, Status = EntryStatus.ACCEPTED,
            ProposedBy = accountId, ReviewedBy = invitation.InvitedBy, Notes = EntryNote,
        };
        _db.ExhibitionEntries.Add(entry);
        invitation.Status = InvitationStatus.ACCEPTED;
        invitation.RespondedAt = DateTimeHelper.Now;
        invitation.Entry = entry;
        await _db.SaveChangesAsync();
        var withdrawn = await ExhibitionEntryRules.WithdrawOverlappingProposalsAsync(_db, submissionId, entry.Id, invitation.Exhibition);
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);

        _logger.LogInformation("Invitation {InvitationId} accepted by student {StudentId} at {Price}", id, studentProfileId, price);
        await _notifications.InvitationAnsweredAsync(id);
        await _notifications.EntriesWithdrawnAsync(withdrawn);
        return entry.Id;
    }

    /// <inheritdoc />
    public async Task DeclineAsync(long id, string? reason, long studentProfileId)
    {
        var text = ExhibitionEntryRules.Clean(reason);
        if (text?.Length > ExhibitionInvitationConfiguration.ReasonMax)
        {
            throw new BusinessException(ReasonTooLongMessage, "Reason");
        }
        var invitation = await OpenAsync(id, studentProfileId);
        // BR-51: an invitation the painting can no longer use (sold, accepted elsewhere at the same time, rating changed)
        // is shown as "no longer available" and cannot be answered either way
        if ((await ReadAsync(_db.ExhibitionInvitations.Where(i => i.Id == id))).Single().State == InvitationState.UNAVAILABLE)
        {
            throw new BusinessException(UnavailableMessage);
        }
        invitation.Status = InvitationStatus.DECLINED;
        invitation.RespondedAt = DateTimeHelper.Now;
        invitation.DeclineReason = text;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Invitation {InvitationId} declined by student {StudentId}", id, studentProfileId);
        await _notifications.InvitationAnsweredAsync(id);
    }

    /// <summary>The student's own invitation (tracked), still waiting for an answer.</summary>
    private async Task<ExhibitionInvitation> OpenAsync(long id, long studentProfileId)
    {
        var invitation = await _db.ExhibitionInvitations.Include(i => i.Exhibition)
            .FirstOrDefaultAsync(i => i.Id == id && i.Submission.StudentId == studentProfileId)
            ?? throw new NotFoundException($"Invitation {id} was not found.");
        if (invitation.Status != InvitationStatus.PENDING)
        {
            throw new BusinessException(NotOpenMessage);
        }
        if (invitation.RespondBy < DateTimeHelper.Today)
        {
            throw new BusinessException(ExpiredMessage);
        }
        // BR-51: checked again when answering – the exhibition may have been moved earlier or cancelled since
        ExhibitionEntryRules.EnsureUpcoming(invitation.Exhibition);
        return invitation;
    }

    // ------------------------------------------------------------------ reading

    /// <summary>The invitations, newest first, with their state today.</summary>
    private async Task<List<InvitationVm>> ReadAsync(IQueryable<ExhibitionInvitation> query)
    {
        var rows = await query.AsNoTracking().OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id).Select(Row).ToListAsync();
        var today = DateTimeHelper.Today;
        foreach (var (vm, status, cancelled, possible) in rows.Select(r => (r.Vm, r.Status, r.Cancelled, r.Possible)))
        {
            vm.State = status switch
            {
                InvitationStatus.ACCEPTED => InvitationState.ACCEPTED,
                InvitationStatus.DECLINED => InvitationState.DECLINED,
                InvitationStatus.WITHDRAWN => InvitationState.WITHDRAWN,
                InvitationStatus.EXPIRED => InvitationState.EXPIRED,
                _ when cancelled => InvitationState.WITHDRAWN,
                _ when vm.RespondBy < today || vm.StartDate <= today => InvitationState.EXPIRED,
                _ => possible ? InvitationState.OPEN : InvitationState.UNAVAILABLE,
            };
        }
        return rows.Select(r => r.Vm).ToList();
    }

    private sealed class RowData
    {
        public InvitationVm Vm { get; set; } = null!;
        public InvitationStatus Status { get; set; }
        public bool Cancelled { get; set; }
        public bool Possible { get; set; }
    }

    /// <summary>Projection; "possible" is the rule of ExhibitionEntryRules.WhereEligible for this exhibition.</summary>
    private static readonly Expression<Func<ExhibitionInvitation, RowData>> Row = i => new RowData
    {
        Status = i.Status,
        Cancelled = i.Exhibition.CancelledAt != null,
        Possible = i.Submission.Competition.Status == CompetitionStatus.GRADED
                   && i.Submission.Evaluation != null
                   && i.Submission.Evaluation.Rating != Rating.DISQUALIFIED
                   && !i.Submission.ExhibitionEntries.Any(e => e.Status == EntryStatus.SOLD || e.ExhibitionId == i.ExhibitionId
                                                               || (e.Status == EntryStatus.ACCEPTED
                                                                   && e.Exhibition.StartDate <= i.Exhibition.EndDate
                                                                   && e.Exhibition.EndDate >= i.Exhibition.StartDate)),
        Vm = new InvitationVm
        {
            Id = i.Id, ExhibitionId = i.ExhibitionId, ExhibitionName = i.Exhibition.Name, Venue = i.Exhibition.Venue, City = i.Exhibition.City,
            StartDate = i.Exhibition.StartDate, EndDate = i.Exhibition.EndDate, SubmissionId = i.SubmissionId, Title = i.Submission.Title,
            HasThumbnail = i.Submission.ThumbnailPath != null, CompetitionTitle = i.Submission.Competition.Title,
            Rating = i.Submission.Evaluation == null ? null : i.Submission.Evaluation.Rating,
            StudentName = i.Submission.Student.Account.FullName, StudentCode = i.Submission.Student.StudentCode,
            InvitedByName = i.InvitedByStaff.Account.FullName, Message = i.Message, RespondBy = i.RespondBy, CreatedAt = i.CreatedAt,
            RespondedAt = i.RespondedAt, DeclineReason = i.DeclineReason, EntryId = i.EntryId,
            AskingPrice = i.Entry == null ? null : i.Entry.AskingPrice,
        },
    };
}
