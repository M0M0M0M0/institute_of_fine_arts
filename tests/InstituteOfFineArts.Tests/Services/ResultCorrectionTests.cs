using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Staff.Evaluations;
using InstituteOfFineArts.Web.ViewModels.Student.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// After publishing: disqualifying an entry found to break the rules
/// (A7: DISQUALIFIED, award revoked, out of the public pages and exhibitions, student told, kept after a reopening),
/// the administrator reopening the results (A7) and the jury's anonymous comments on
/// "Best Works" (A8).
/// </summary>
public class ResultCorrectionTests
{
    private static readonly DateOnly Today = DateTimeHelper.Today;

    private long _staff;
    private long _judge1;
    private long _judge2;
    private long _studentId;
    private long _studentAccount;
    private readonly Mock<INotificationService> _notifications = new();

    private AppDbContext CreateDb()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        StaffProfile Person(string user, string name, Role role, string code) => new()
        {
            StaffCode = code, JoinedDate = new DateOnly(2024, 1, 1),
            Account = new Account { Username = user, FullName = name, Email = user + "@ifa.local", Role = role, PasswordHash = "x", Active = true },
        };
        var staff = Person("staff01", "Tran Thi Mai", Role.STAFF, "NV0001");
        var j1 = Person("teacher01", "Le Minh Hoang", Role.TEACHER, "NV0003");
        var j2 = Person("teacher02", "Pham Thu Ha", Role.TEACHER, "NV0004");
        var student = new StudentProfile
        {
            StudentCode = "HV0001", EnrollmentDate = new DateOnly(2025, 9, 1), CourseName = "Painting",
            Account = new Account { Username = "student01", FullName = "Nguyen Van An", Email = "st@ifa.local", Role = Role.STUDENT, PasswordHash = "x" },
        };
        db.StaffProfiles.AddRange(staff, j1, j2);
        db.StudentProfiles.Add(student);
        db.SaveChanges();
        (_staff, _judge1, _judge2, _studentId, _studentAccount) = (staff.Id, j1.Id, j2.Id, student.Id, student.AccountId);
        return db;
    }

    /// <summary>
    /// A competition graded by judge1 (chair) and judge2 and then published: one entry with 95 / 90 → BEST, First
    /// Prize.
    /// </summary>
    private async Task<(Competition Competition, Submission Entry)> PublishedAsync(AppDbContext db)
    {
        var c = new Competition
        {
            Code = "CT2026-09", Title = "City at Night", StartDate = Today.AddDays(-30).Opens(), EndDate = Today.AddDays(-5).Closes(),
            Status = CompetitionStatus.CLOSED, CreatedBy = _staff,
        };
        db.Competitions.Add(c);
        db.SaveChanges();
        db.CompetitionJudges.AddRange(
            new CompetitionJudge { CompetitionId = c.Id, JudgeId = _judge1, IsChair = true },
            new CompetitionJudge { CompetitionId = c.Id, JudgeId = _judge2 });
        var criterion = new GradingCriterion { Name = "Overall" };
        db.GradingCriteria.Add(criterion);
        db.SaveChanges();
        var cc = new CompetitionCriterion { CompetitionId = c.Id, CriterionId = criterion.Id, WeightPercent = 100m };
        db.CompetitionCriteria.Add(cc);
        db.CompetitionAwards.Add(new CompetitionAward { CompetitionId = c.Id, AwardName = "First Prize", Rank = 1, PrizeValue = 500m, Quantity = 1 });
        var s = new Submission
        {
            CompetitionId = c.Id, StudentId = _studentId, Title = "Neon Street", ImagePath = "p.jpg", OriginalFileName = "p.jpg",
            FileSize = 10, TextContent = "A poem", Description = "Why", SubmittedAt = c.StartDate.At(new TimeOnly(10, 0)),
        };
        db.Submissions.Add(s);
        db.SaveChanges();

        var grading = new EvaluationService(db, NullLogger<EvaluationService>.Instance);
        EvaluationFormVm Grade(decimal score, string strengths, string? improve) => new()
        {
            PositivePoints = strengths, ImprovementAreas = improve,
            Scores = [new CriterionScoreVm { CompetitionCriterionId = cc.Id, Score = score }],
        };
        await grading.SaveAsync(s.Id, _judge2, Grade(90m, "Bold colours", "Perspective"));
        await grading.SaveAsync(s.Id, _judge1, Grade(95m, "Strong composition", null));
        await Results(db).PublishAsync(c.Id, null, _staff);
        return (c, s);
    }

    private CompetitionResultService Results(AppDbContext db) => new(db, NullLogger<CompetitionResultService>.Instance, _notifications.Object);

    private ResultCorrectionService Corrections(AppDbContext db) => new(db, _notifications.Object, NullLogger<ResultCorrectionService>.Instance);

    /// <summary>
    /// BR-40 after a reopening: while the results are not published a proposal cannot be accepted; published again with
    /// the entry disqualified by the jury, the paintings not sold yet leave their exhibitions and the student is told; a
    /// sale stays. A lower rating alone changes nothing (any rating may be shown, 14/12/2026).
    /// </summary>
    [Fact]
    public async Task Reopen_Disqualified_LeavesExhibitions()
    {
        using var db = CreateDb();
        var (c, s) = await PublishedAsync(db);
        Exhibition Show(string name, int start) => new()
        {
            Name = name, Venue = "Hall", City = "Hanoi", StartDate = Today.AddDays(start), EndDate = Today.AddDays(start + 3), CreatedBy = _staff,
            Status = ExhibitionStatus.UPCOMING,
        };
        var shows = new[] { Show("A", 10), Show("B", 20), Show("C", 30) };
        db.Exhibitions.AddRange(shows);
        db.SaveChanges();
        ExhibitionEntry Entry(int i, EntryStatus status) => new()
        {
            ExhibitionId = shows[i].Id, SubmissionId = s.Id, AskingPrice = 200m, Status = status, ProposedBy = _studentAccount,
        };
        var entries = new[] { Entry(0, EntryStatus.PENDING), Entry(1, EntryStatus.ACCEPTED), Entry(2, EntryStatus.SOLD) };
        db.ExhibitionEntries.AddRange(entries);
        db.SaveChanges();

        await Corrections(db).ReopenAsync(c.Id, "Wrong scores", _staff);
        var sales = new ExhibitionEntryService(db, NullLogger<ExhibitionEntryService>.Instance, _notifications.Object);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => sales.AcceptAsync(entries[0].Id, _staff));
        Assert.Equal(ExhibitionEntryRules.NotEligibleMessage, ex.Message);

        // BR-23: the staff disqualify it before publishing again (judges no longer can)
        await Corrections(db).DisqualifyAsync(s.Id, "Copied from a book", _staff);
        await Results(db).PublishAsync(c.Id, null, _staff);

        Assert.Equal([EntryStatus.WITHDRAWN, EntryStatus.WITHDRAWN, EntryStatus.SOLD], entries.Select(e => e.Status));
        Assert.Contains("was disqualified", entries[0].RejectReason);
        _notifications.Verify(n => n.EntriesWithdrawnAsync(It.Is<IReadOnlyCollection<long>>(ids => ids.Count == 2)), Times.Once);
    }

    /// <summary>The comments come from the judges wherever a result is shown: the student's results, the staff page, the history, RPT-06.</summary>
    [Fact]
    public async Task Comments_ComeFromTheJudges()
    {
        using var db = CreateDb();
        var (_, s) = await PublishedAsync(db);

        var mine = (await new StudentResultService(db).SearchMyResultsAsync(_studentId, new MyResultSearchVm())).Items.Single();
        Assert.Contains("Strong composition", mine.PositivePoints);
        Assert.Contains("Bold colours", mine.PositivePoints);
        Assert.Contains("Perspective", mine.ImprovementAreas);
        Assert.True(mine.PositivePoints!.IndexOf("Strong", StringComparison.Ordinal) < mine.PositivePoints.IndexOf("Bold", StringComparison.Ordinal), "chair first");

        var staff = new StaffSubmissionService(db);
        Assert.Contains("Bold colours", (await staff.GetDetailsAsync(s.Id)).Evaluation!.PositivePoints);
        Assert.Contains("Bold colours", (await staff.GetStudentHistoryAsync(_studentId)).Entries.Single().Evaluation!.PositivePoints);
    }

    /// <summary>
    /// A7: disqualified after publishing → DISQUALIFIED with the reason, award revoked (so no longer public), pending
    /// and accepted exhibition proposals rejected, a sale kept, the student told.
    /// </summary>
    [Fact]
    public async Task Disqualify_AfterPublishing()
    {
        using var db = CreateDb();
        var (_, s) = await PublishedAsync(db);
        Assert.NotNull(await db.AwardsIssued.SingleOrDefaultAsync());
        var x = new Exhibition { Name = "Spring Show", Venue = "Hall A", City = "Hanoi", StartDate = Today.AddDays(10), EndDate = Today.AddDays(20), CreatedBy = _staff };
        db.Exhibitions.Add(x);
        db.SaveChanges();
        ExhibitionEntry Proposal(EntryStatus status) => new() { ExhibitionId = x.Id, SubmissionId = s.Id, AskingPrice = 100m, Status = status, ProposedBy = _studentAccount };
        db.ExhibitionEntries.AddRange(Proposal(EntryStatus.ACCEPTED), Proposal(EntryStatus.SOLD));
        db.SaveChanges();

        var changes = await Corrections(db).DisqualifyAsync(s.Id, "  Copied from a published photo  ", _staff);

        var entry = await db.Submissions.Include(e => e.Evaluation).Include(e => e.Competition).AsNoTracking().SingleAsync();
        Assert.Equal("Copied from a published photo", entry.DisqualifiedReason);
        Assert.Equal(Rating.DISQUALIFIED, entry.Evaluation!.Rating);
        Assert.Null(entry.Evaluation.TotalScore);
        Assert.Contains("Copied from a published photo", entry.Evaluation.NegativePoints);
        Assert.Empty(db.AwardsIssued);
        Assert.False(SubmissionImagePolicy.IsPublic(entry));
        Assert.Equal([EntryStatus.REJECTED, EntryStatus.SOLD], db.ExhibitionEntries.AsNoTracking().OrderBy(e => e.Id).Select(e => e.Status));
        Assert.Contains("Award revoked: First Prize", changes);
        _notifications.Verify(n => n.NotifyAsync(It.Is<IEnumerable<long>>(ids => ids.Single() == _studentAccount),
            ResultCorrectionService.DisqualifiedTitle, It.IsAny<string>(), It.IsAny<string?>(), true, It.IsAny<CancellationToken>()), Times.Once);

        var again = await Assert.ThrowsAsync<BusinessException>(() => Corrections(db).DisqualifyAsync(s.Id, "Again", _staff));
        Assert.Equal(ResultCorrectionService.AlreadyDisqualifiedMessage, again.Message);
    }

    /// <summary>
    /// BR-23: a reason is required; the staff disqualify once submissions are closed, before publishing too (the entry
    /// leaves the ranking, nobody is told yet), never while the competition still takes entries.
    /// </summary>
    [Fact]
    public async Task Disqualify_NeedsReason_AndClosedSubmissions()
    {
        using var db = CreateDb();
        var (c, s) = await PublishedAsync(db);
        var noReason = await Assert.ThrowsAsync<BusinessException>(() => Corrections(db).DisqualifyAsync(s.Id, "  ", _staff));
        Assert.Equal(ResultCorrectionService.ReasonRequiredMessage, noReason.Message);

        await Corrections(db).ReopenAsync(c.Id, "Score typed wrong", _staff);
        var competition = await db.Competitions.SingleAsync();
        var end = competition.EndDate;
        competition.EndDate = DateTimeHelper.Now.AddDays(1);
        db.SaveChanges();
        var open = await Assert.ThrowsAsync<BusinessException>(() => Corrections(db).DisqualifyAsync(s.Id, "Copied", _staff));
        Assert.Equal(ResultCorrectionService.NotPublishedMessage, open.Message);

        competition.EndDate = end;
        db.SaveChanges();
        _notifications.Invocations.Clear();
        await Corrections(db).DisqualifyAsync(s.Id, "Copied", _staff);
        Assert.Equal(Rating.DISQUALIFIED, (await db.Evaluations.AsNoTracking().SingleAsync()).Rating);
        Assert.Empty(_notifications.Invocations.Where(i => i.Method.Name == nameof(INotificationService.NotifyAsync)));
    }

    /// <summary>
    /// A7: reopening puts the competition back to CLOSED without awards and tells the jury; the judges can regrade and
    /// staff publish again. A disqualification made after publishing survives the new publication.
    /// </summary>
    [Fact]
    public async Task Reopen_ThenPublishAgain_DisqualificationKept()
    {
        using var db = CreateDb();
        var (c, s) = await PublishedAsync(db);
        await Corrections(db).DisqualifyAsync(s.Id, "Copied", _staff);

        await Corrections(db).ReopenAsync(c.Id, "Score typed wrong", _staff);

        var reopened = await db.Competitions.AsNoTracking().SingleAsync();
        Assert.Equal(CompetitionStatus.CLOSED, CompetitionStatusResolver.Resolve(reopened));
        Assert.Null(reopened.PublishedAt);
        Assert.Empty(db.AwardsIssued);
        _notifications.Verify(n => n.NotifyAsync(It.Is<IEnumerable<long>>(ids => ids.Count() == 2),
            ResultCorrectionService.ReopenedTitle, It.IsAny<string>(), It.IsAny<string?>(), false, It.IsAny<CancellationToken>()), Times.Once);

        await Results(db).PublishAsync(c.Id, null, _staff);
        Assert.Equal(Rating.DISQUALIFIED, (await db.Evaluations.AsNoTracking().SingleAsync()).Rating);
        Assert.Empty(db.AwardsIssued);

        await Corrections(db).ReopenAsync(c.Id, "Once more", _staff);
        var twice = await Assert.ThrowsAsync<BusinessException>(() => Corrections(db).ReopenAsync(c.Id, "Again", _staff));
        Assert.Equal(ResultCorrectionService.ReopenNotPublishedMessage, twice.Message);
        await Assert.ThrowsAsync<NotFoundException>(() => Corrections(db).ReopenAsync(999, "x", _staff));
    }

    /// <summary>Reopening takes the awards back: the winner is told (with e-mail), and told again when they are given again.</summary>
    [Fact]
    public async Task Reopen_TellsTheWinner_ThenPublishTellsAgain()
    {
        using var db = CreateDb();
        var (c, _) = await PublishedAsync(db);
        Assert.Single(db.AwardsIssued);

        await Corrections(db).ReopenAsync(c.Id, "Score typed wrong", _staff);

        _notifications.Verify(n => n.NotifyAsync(It.Is<IEnumerable<long>>(ids => ids.SequenceEqual(new[] { _studentAccount })),
            ResultCorrectionService.AwardWithdrawnTitle, It.Is<string>(m => m.Contains("\"First Prize\"")), It.IsAny<string?>(), true,
            It.IsAny<CancellationToken>()), Times.Once);
        _notifications.Verify(n => n.NotifyAsync(It.Is<IEnumerable<long>>(ids => !ids.Any()),
            ResultCorrectionService.ResultsUnderReviewTitle, It.IsAny<string>(), It.IsAny<string?>(), false, It.IsAny<CancellationToken>()), Times.Once);

        await Results(db).PublishAsync(c.Id, null, _staff);
        _notifications.Verify(n => n.AwardIssuedAsync(It.IsAny<long>()), Times.Exactly(2));
    }

    /// <summary>
    /// A8: "Best Works" shows each judge's strengths and areas of improvement, chair first, without names or scores; a
    /// judge removed from the jury is left out.
    /// </summary>
    [Fact]
    public async Task BestWorks_ShowJudgesCommentsAnonymously()
    {
        using var db = CreateDb();
        await PublishedAsync(db);
        var service = new StudentResultService(db);

        var item = Assert.Single((await service.SearchBestWorksAsync(new BestWorkSearchVm())).Items);
        Assert.Equal([new JudgeRemarkVm("Strong composition", null), new JudgeRemarkVm("Bold colours", "Perspective")],
            item.JudgeRemarks);

        db.CompetitionJudges.Remove(await db.CompetitionJudges.SingleAsync(j => j.JudgeId == _judge2));
        db.SaveChanges();
        item = Assert.Single((await service.SearchBestWorksAsync(new BestWorkSearchVm())).Items);
        Assert.Single(item.JudgeRemarks);
    }
}
