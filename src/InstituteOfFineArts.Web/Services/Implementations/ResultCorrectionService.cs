using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Admin.Results;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Correcting published results. Taking the award away (BR-33) is not enough on its own:
/// a plagiarised painting would keep its BEST rating, stay public and could still be exhibited and sold, and a grading
/// mistake could only be fixed in the database, outside the activity log.
/// <list type="bullet">
/// <item><b>Disqualify after publishing</b> (staff or administrator, reason required): the entry keeps the reason
/// (submission.disqualified_reason) so it stays DISQUALIFIED even if the results are later reopened and published
/// again (<see cref="JuryResults"/>); its result becomes DISQUALIFIED, its award is revoked, so it leaves the gallery
/// and the public pages (they only show BEST or awarded entries), it can no longer be proposed to an exhibition and its
/// pending or accepted proposals are rejected. A sale already made is not undone. The student is told.</item>
/// <item><b>Reopen the results</b> (administrator only, reason required): the competition goes back to CLOSED, the
/// awards given by publishing are removed (publishing again gives them from the new ranking), the judges may change
/// their grades and staff publish again. The jury is told. The students see no result until it is published again.</item>
/// </list>
/// Both run in a transaction with the competition locked (<see cref="CompetitionWriteLock"/>), like publishing.
/// </summary>
public class ResultCorrectionService : IResultCorrectionService
{
    /// <summary>The entry's competition is not published.</summary>
    public const string NotPublishedMessage = "An entry can be disqualified once the submissions are closed.";

    /// <summary>Already disqualified.</summary>
    public const string AlreadyDisqualifiedMessage = "This entry is already disqualified.";

    /// <summary>Reopening a competition that is not published.</summary>
    public const string ReopenNotPublishedMessage = "The results of this competition are not published, so there is nothing to reopen.";

    /// <summary>Missing reason.</summary>
    public const string ReasonRequiredMessage = "Please give the reason.";

    /// <summary>Reason too long.</summary>
    public const string ReasonTooLongMessage = "The reason must be at most 1000 characters.";

    /// <summary>Title of the student's notification.</summary>
    public const string DisqualifiedTitle = "Entry disqualified";

    /// <summary>Title of the jury's notification.</summary>
    public const string ReopenedTitle = "Results reopened";

    /// <summary>Notification title for a winner whose award was taken back when the results were reopened.</summary>
    public const string AwardWithdrawnTitle = "Award withdrawn for now";

    /// <summary>Notification title for the other students of a reopened competition.</summary>
    public const string ResultsUnderReviewTitle = "Results under review";

    private const int MaxRejectReason = 500, MaxEvaluationText = 2000;

    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ILogger<ResultCorrectionService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ResultCorrectionService(AppDbContext db, INotificationService notifications, ILogger<ResultCorrectionService> logger)
    {
        _db = db;
        _notifications = notifications;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> DisqualifyAsync(long submissionId, string? reason, long staffProfileId)
    {
        var why = CheckReason(reason);
        var competitionId = await _db.Submissions.AsNoTracking().Where(s => s.Id == submissionId)
                                .Select(s => (long?)s.CompetitionId).FirstOrDefaultAsync()
                            ?? throw new NotFoundException($"Submission {submissionId} was not found.");

        await using var transaction = await CompetitionWriteLock.BeginAsync(_db, competitionId);
        var entry = await _db.Submissions
            .Include(s => s.Competition)
            .Include(s => s.Evaluation)
            .Include(s => s.AwardIssued).ThenInclude(a => a!.CompetitionAward)
            .Include(s => s.ExhibitionEntries).ThenInclude(e => e.Exhibition)
            .Include(s => s.Student)
            .FirstAsync(s => s.Id == submissionId);
        // BR-23: the staff or the administrator disqualify, after the deadline (CLOSED) or after publishing (GRADED)
        var status = CompetitionStatusResolver.Resolve(entry.Competition);
        if (status is not (CompetitionStatus.CLOSED or CompetitionStatus.GRADED))
        {
            throw new BusinessException(NotPublishedMessage);
        }
        if (entry.DisqualifiedReason != null || entry.Evaluation?.Rating == Rating.DISQUALIFIED)
        {
            throw new BusinessException(AlreadyDisqualifiedMessage);
        }

        var now = DateTimeHelper.Now;
        entry.DisqualifiedReason = why;
        entry.DisqualifiedAt = now;
        if (status == CompetitionStatus.CLOSED)
        {
            // Before publishing: the entry needs no grade any more and leaves the ranking; nobody is told yet, the student
            // sees it with the results
            await _db.SaveChangesAsync();
            await JuryResults.RecomputeAsync(_db, entry.CompetitionId, entry.Id);
            await CompetitionWriteLock.CommitAsync(transaction);
            _logger.LogInformation("Submission {SubmissionId} of competition {Code} disqualified before publishing by staff {StaffId}",
                entry.Id, entry.Competition.Code, staffProfileId);
            return [$"Disqualified before publishing: \"{entry.Title}\". Reason: {why}"];
        }

        var changes = new List<string> { $"Disqualified after publishing: \"{entry.Title}\". Reason: {why}" };

        // The result (an entry of a published competition has one; one made before juries may lack it)
        var evaluation = entry.Evaluation;
        if (evaluation == null)
        {
            evaluation = new Evaluation { SubmissionId = entry.Id, EvaluatedBy = staffProfileId };
            _db.Evaluations.Add(evaluation);
        }
        changes.Add($"Result: {evaluation.Rating} → DISQUALIFIED");
        evaluation.Rating = Rating.DISQUALIFIED;
        evaluation.TotalScore = null;
        evaluation.NegativePoints = Cut(JuryResults.DisqualifiedByStaff(why), MaxEvaluationText);
        evaluation.EvaluatedAt = now;

        // Award revoked (BR-33), so the painting also leaves the gallery and the public pages
        if (entry.AwardIssued is { } award)
        {
            _db.AwardsIssued.Remove(award);
            changes.Add($"Award revoked: {award.CompetitionAward.AwardName}");
        }

        // Exhibition proposals not sold yet are rejected; a sale already made stays as it is
        foreach (var proposal in entry.ExhibitionEntries.Where(e => e.Status is EntryStatus.PENDING or EntryStatus.ACCEPTED))
        {
            proposal.Status = EntryStatus.REJECTED;
            proposal.RejectReason = Cut($"The painting was disqualified from its competition: {why}", MaxRejectReason);
            proposal.ReviewedBy = staffProfileId;
            changes.Add($"Exhibition proposal rejected: {proposal.Exhibition.Name}");
        }
        if (entry.ExhibitionEntries.Any(e => e.Status == EntryStatus.SOLD))
        {
            changes.Add("A sale already made at an exhibition is kept.");
        }

        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);
        _logger.LogInformation("Submission {SubmissionId} of competition {Code} disqualified after publishing by staff {StaffId}",
            entry.Id, entry.Competition.Code, staffProfileId);

        await _notifications.NotifyAsync([entry.Student.AccountId], DisqualifiedTitle,
            $"Your entry \"{entry.Title}\" in the competition \"{entry.Competition.Title}\" has been disqualified after the results were published. Reason: {why}",
            NotificationService.ResultsLink, sendEmail: true);
        return changes;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReopenAsync(long competitionId, string? reason, long adminProfileId)
    {
        var why = CheckReason(reason);
        await using var transaction = await CompetitionWriteLock.BeginAsync(_db, competitionId);
        var competition = await _db.Competitions.FirstOrDefaultAsync(c => c.Id == competitionId)
                          ?? throw new NotFoundException($"Competition {competitionId} was not found.");
        if (CompetitionStatusResolver.Resolve(competition) != CompetitionStatus.GRADED)
        {
            throw new BusinessException(ReopenNotPublishedMessage);
        }

        // The awards come from the ranking when publishing again
        var awards = await _db.AwardsIssued.Include(a => a.CompetitionAward).Include(a => a.Submission).ThenInclude(s => s.Student)
            .Where(a => a.CompetitionAward.CompetitionId == competitionId).ToListAsync();
        _db.AwardsIssued.RemoveRange(awards);

        // BR-29: otherwise the passed dates would keep the grading closed and publish the same results again at once
        var dates = await _db.CompetitionMilestones
            .Where(m => m.CompetitionId == competitionId && (m.Type == MilestoneType.GRADING_END || m.Type == MilestoneType.RESULTS)).ToListAsync();
        _db.CompetitionMilestones.RemoveRange(dates);

        competition.Status = CompetitionStatus.CLOSED;
        competition.PublishedAt = null;
        competition.PublishedBy = null;
        await _db.SaveChangesAsync();
        await CompetitionWriteLock.CommitAsync(transaction);
        _logger.LogInformation("Results of competition {Code} reopened by administrator {AdminId} ({AwardCount} award(s) removed)",
            competition.Code, adminProfileId, awards.Count);

        var jury = await _db.CompetitionJudges.AsNoTracking().Where(j => j.CompetitionId == competitionId)
            .Select(j => j.Judge.AccountId).ToListAsync();
        await _notifications.NotifyAsync(jury, ReopenedTitle,
            $"The results of the competition \"{competition.Title}\" have been reopened, so you can change your grades again. Reason: {why}",
            NotificationService.JuryCompetitionLink(competitionId), sendEmail: false);

        // The students lose their results until they are published again: the winners are told their award is
        // withdrawn for now (bell, e-mail, push), the others that the results are being reviewed
        var winners = awards.GroupBy(a => a.Submission.Student.AccountId).ToList();
        foreach (var w in winners)
        {
            await _notifications.NotifyAsync([w.Key], AwardWithdrawnTitle,
                $"The results of the competition \"{competition.Title}\" are being reviewed again, so your award "
                + string.Join(", ", w.Select(a => $"\"{a.CompetitionAward.AwardName}\"")) + " is withdrawn for now. "
                + "You will be told when the results are published again.",
                NotificationService.ResultsLink, sendEmail: true);
        }
        var winnerAccounts = winners.Select(w => w.Key).ToHashSet();
        var others = (await _db.Submissions.AsNoTracking().Where(s => s.CompetitionId == competitionId)
            .Select(s => s.Student.AccountId).Distinct().ToListAsync()).Where(a => !winnerAccounts.Contains(a)).ToList();
        await _notifications.NotifyAsync(others, ResultsUnderReviewTitle,
            $"The results of the competition \"{competition.Title}\" are being reviewed again. You will be told when they are published again.",
            NotificationService.ResultsLink, sendEmail: false);

        return
        [
            $"Results reopened: back to CLOSED. Reason: {why}",
            awards.Count == 0 ? "No award was given." : $"Awards removed: {string.Join(", ", awards.Select(a => a.CompetitionAward.AwardName))}",
            .. dates.Select(m => $"Milestone removed: {m.Date:dd MMM yyyy} – {m.Title}"),
        ];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublishedCompetitionVm>> GetPublishedAsync()
        => await _db.Competitions.AsNoTracking()
            .Where(c => c.Status == CompetitionStatus.GRADED)
            .OrderByDescending(c => c.PublishedAt).ThenByDescending(c => c.Id)
            .Select(c => new PublishedCompetitionVm(c.Id, c.Code, c.Title, c.PublishedAt, c.Submissions.Count,
                c.Submissions.Count(s => s.AwardIssued != null), c.Submissions.Count(s => s.DisqualifiedReason != null)))
            .ToListAsync();

    /// <inheritdoc />
    public async Task<PublishedResultsVm> GetResultsAsync(long competitionId)
    {
        var vm = await _db.Competitions.AsNoTracking()
                     .Where(c => c.Id == competitionId && c.Status == CompetitionStatus.GRADED)
                     .Select(c => new PublishedResultsVm { Id = c.Id, Code = c.Code, Title = c.Title, PublishedAt = c.PublishedAt })
                     .FirstOrDefaultAsync()
                 ?? throw new NotFoundException($"Published competition {competitionId} was not found.");
        var rows = await _db.Submissions.AsNoTracking().Where(s => s.CompetitionId == competitionId)
            .Select(s => new
            {
                s.Id, s.Title, Student = s.Student.Account.FullName, s.Student.StudentCode,
                Rating = s.Evaluation == null ? (Rating?)null : s.Evaluation.Rating,
                Score = s.Evaluation == null ? null : s.Evaluation.TotalScore,
                Award = s.AwardIssued == null ? null : s.AwardIssued.CompetitionAward.AwardName,
                s.DisqualifiedReason,
            })
            .ToListAsync();
        vm.Entries = rows
            .OrderBy(r => r.Rating == Rating.DISQUALIFIED).ThenByDescending(r => r.Score).ThenBy(r => r.Title)
            .Select(r => new PublishedEntryVm(r.Id, r.Title, r.Student, r.StudentCode, r.Rating,
                r.Score is { } score ? Math.Round(score, 2, MidpointRounding.AwayFromZero) : null, r.Award, r.DisqualifiedReason))
            .ToList();
        return vm;
    }

    /// <summary>The trimmed reason, or a BusinessException (field Reason).</summary>
    private static string CheckReason(string? reason)
    {
        var why = reason?.Trim();
        if (string.IsNullOrEmpty(why))
        {
            throw new BusinessException(ReasonRequiredMessage, nameof(CorrectionReasonVm.Reason));
        }
        if (why.Length > CorrectionReasonVm.MaxLength)
        {
            throw new BusinessException(ReasonTooLongMessage, nameof(CorrectionReasonVm.Reason));
        }
        return why;
    }

    /// <summary>Cuts a text to a maximum length.</summary>
    private static string Cut(string text, int max) => text.Length <= max ? text : text[..max];
}
