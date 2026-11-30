using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Admin.Staff;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using InstituteOfFineArts.Web.ViewModels.Staff.Evaluations;
using InstituteOfFineArts.Web.ViewModels.Staff.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// The jury while grading (review 26/11/2026, cluster 3): a judge who already graded can be removed, their grades are
/// kept but no longer count or show, and count again when the judge is put back (A2, B11); a member locked meanwhile
/// does not block the form (A2); the deadline cannot be extended once one judge graded (A3); a judge does not see the
/// jury's result before publishing (A4); a judge is locked instead of deleted and keeps the TEACHER role while on an
/// open jury (B3, A2); the rating comes from the unrounded average (B12).
/// </summary>
public class JuryChangeTests
{
    private static readonly DateOnly Today = DateTimeHelper.Today;

    private long _staff;
    private long _staffAccount;
    private long _judge1;
    private long _judge2;
    private long _outsider;
    private long _studentId;

    /// <summary>Empty in-memory database with one staff member, three teachers and one student.</summary>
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
        var outsider = Person("teacher03", "Vo Quoc Bao", Role.TEACHER, "NV0005");
        var student = new StudentProfile
        {
            StudentCode = "HV0001", EnrollmentDate = new DateOnly(2025, 9, 1), CourseName = "Painting",
            Account = new Account { Username = "student01", FullName = "Nguyen Van An", Email = "st@ifa.local", Role = Role.STUDENT, PasswordHash = "x" },
        };
        db.StaffProfiles.AddRange(staff, j1, j2, outsider);
        db.StudentProfiles.Add(student);
        db.SaveChanges();
        (_staff, _staffAccount, _judge1, _judge2, _outsider, _studentId) = (staff.Id, staff.AccountId, j1.Id, j2.Id, outsider.Id, student.Id);
        return db;
    }

    private static EvaluationService Grading(AppDbContext db) => new(db, NullLogger<EvaluationService>.Instance);

    private static CompetitionService Competitions(AppDbContext db)
        => new(db, new Mock<IFileStorageService>().Object, NullLogger<CompetitionService>.Instance, new Mock<INotificationService>().Object);

    /// <summary>
    /// A CLOSED competition (deadline 5 days ago) with one entry, judge1 (chair) and judge2 on the jury and two
    /// criteria: Creativity 60 %, Technique 40 %.
    /// </summary>
    private (Competition Competition, Submission Entry, long Creativity, long Technique) AddClosed(AppDbContext db)
    {
        var c = new Competition
        {
            Code = "CT2026-09", Title = "City at Night", StartDate = Today.AddDays(-30), EndDate = Today.AddDays(-5),
            Status = CompetitionStatus.CLOSED, CreatedBy = _staff,
        };
        db.Competitions.Add(c);
        db.SaveChanges();
        db.CompetitionJudges.AddRange(
            new CompetitionJudge { CompetitionId = c.Id, JudgeId = _judge1, IsChair = true },
            new CompetitionJudge { CompetitionId = c.Id, JudgeId = _judge2 });
        var g1 = new GradingCriterion { Name = "Creativity" };
        var g2 = new GradingCriterion { Name = "Technique" };
        db.GradingCriteria.AddRange(g1, g2);
        db.SaveChanges();
        var c1 = new CompetitionCriterion { CompetitionId = c.Id, CriterionId = g1.Id, WeightPercent = 60m, SortOrder = 0 };
        var c2 = new CompetitionCriterion { CompetitionId = c.Id, CriterionId = g2.Id, WeightPercent = 40m, SortOrder = 1 };
        db.CompetitionCriteria.AddRange(c1, c2);
        var s = new Submission
        {
            CompetitionId = c.Id, StudentId = _studentId, Title = "Neon Street", ImagePath = "p.jpg", OriginalFileName = "p.jpg",
            FileSize = 10, TextContent = "A poem", Description = "Why I painted it", SubmittedAt = c.StartDate.ToDateTime(new TimeOnly(10, 0)),
        };
        db.Submissions.Add(s);
        db.SaveChanges();
        return (c, s, c1.Id, c2.Id);
    }

    /// <summary>Grade with the two scores.</summary>
    private static EvaluationFormVm Grade(long creativity, decimal cScore, long technique, decimal tScore) => new()
    {
        PositivePoints = "Strong composition",
        Scores =
        [
            new CriterionScoreVm { CompetitionCriterionId = creativity, Score = cScore },
            new CriterionScoreVm { CompetitionCriterionId = technique, Score = tScore },
        ],
    };

    /// <summary>The edit form of the competition with the given jury (dates unchanged, criteria left as they are).</summary>
    private static CompetitionFormVm JuryForm(Competition c, params long[] judges) => new CompetitionFormVm
    {
        Title = c.Title, StartDate = c.StartDate, EndDate = c.EndDate, JudgeIds = judges.ToList(),
        ChairId = judges.Length > 0 ? judges[0] : null,
    }.WithSchedule();

    /// <summary>
    /// A2 / B11: removing a judge who graded keeps their grade in the database but takes it out of the result and the
    /// score sheet; putting them back counts it again without regrading.
    /// </summary>
    [Fact]
    public async Task RemoveGradedJudge_GradeKeptButNotCounted_CountsAgainWhenPutBack()
    {
        using var db = CreateDb();
        var (c, s, cr, te) = AddClosed(db);
        await Grading(db).SaveAsync(s.Id, _judge1, Grade(cr, 95m, te, 80m)); // 89
        await Grading(db).SaveAsync(s.Id, _judge2, Grade(cr, 70m, te, 70m)); // 70
        Assert.Equal(79.5m, (await db.Evaluations.SingleAsync()).TotalScore);

        var removed = await Competitions(db).UpdateAsync(c.Id, JuryForm(c, _judge1));

        Assert.Contains("Judge removed: Pham Thu Ha (their grades are kept but no longer count)", removed);
        Assert.Equal(2, await db.JudgeEvaluations.CountAsync());
        Assert.Equal(89m, (await db.Evaluations.AsNoTracking().SingleAsync()).TotalScore);
        var sheet = await Grading(db).GetScoreSheetAsync(s.Id, new ScoreSheetViewer(RoleNames.Staff, _staff));
        Assert.Equal("Le Minh Hoang", Assert.Single(sheet!.Judges).Name);

        var back = await Competitions(db).UpdateAsync(c.Id, JuryForm(c, _judge1, _judge2));

        Assert.Contains("Judge added again: Pham Thu Ha (their earlier grades count again)", back);
        Assert.Equal(79.5m, (await db.Evaluations.AsNoTracking().SingleAsync()).TotalScore);
    }

    /// <summary>B11: when everybody leaves the jury nobody's grades count, so the result row goes.</summary>
    [Fact]
    public async Task RemoveWholeJury_ResultRemoved_GradesKept()
    {
        using var db = CreateDb();
        var (c, s, cr, te) = AddClosed(db);
        await Grading(db).SaveAsync(s.Id, _judge1, Grade(cr, 95m, te, 80m));
        await Grading(db).SaveAsync(s.Id, _judge2, Grade(cr, 70m, te, 70m));

        await Competitions(db).UpdateAsync(c.Id, JuryForm(c));

        Assert.Empty(db.Evaluations);
        Assert.Equal(2, await db.JudgeEvaluations.CountAsync());
    }

    /// <summary>A2: a member locked after joining the jury does not stop the form from being saved; a new member must still be an active teacher.</summary>
    [Fact]
    public async Task LockedMember_FormStillSaves_NewMemberMustBeActive()
    {
        using var db = CreateDb();
        var (c, _, _, _) = AddClosed(db);
        var j2 = await db.Accounts.SingleAsync(a => a.Username == "teacher02");
        j2.Active = false;
        db.SaveChanges();

        await Competitions(db).UpdateAsync(c.Id, JuryForm(c, _judge1, _judge2));
        Assert.Equal(2, await db.CompetitionJudges.CountAsync());

        var outsider = await db.Accounts.SingleAsync(a => a.Username == "teacher03");
        outsider.Active = false;
        db.SaveChanges();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions(db).UpdateAsync(c.Id, JuryForm(c, _judge1, _judge2, _outsider)));
        Assert.Equal(CompetitionService.NotTeacherMessage, ex.Message);
    }

    /// <summary>A3: one judge graded (no result row yet) → the deadline can no longer be extended.</summary>
    [Fact]
    public async Task Extend_AfterOneJudgeGraded_Refused()
    {
        using var db = CreateDb();
        var (c, s, cr, te) = AddClosed(db);
        await Grading(db).SaveAsync(s.Id, _judge1, Grade(cr, 95m, te, 80m));
        Assert.Empty(db.Evaluations);

        var form = JuryForm(c, _judge1, _judge2);
        form.EndDate = Today.AddDays(5);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions(db).UpdateAsync(c.Id, form));
        Assert.Equal(CompetitionService.ExtendAfterGradingMessage, ex.Message);
    }

    /// <summary>
    /// A4 (BR-22): before publishing a judge sees whether they graded, never the jury's rating (details, list, rating
    /// filter); staff still see it, and so does the judge once the results are published.
    /// </summary>
    [Fact]
    public async Task Judge_SeesJuryResult_OnlyAfterPublishing()
    {
        using var db = CreateDb();
        var (c, s, cr, te) = AddClosed(db);
        await Grading(db).SaveAsync(s.Id, _judge1, Grade(cr, 95m, te, 95m));
        await Grading(db).SaveAsync(s.Id, _judge2, Grade(cr, 90m, te, 90m));
        var service = new StaffSubmissionService(db);

        var details = await service.GetDetailsAsync(s.Id, _judge1);
        Assert.Null(details.Evaluation);
        Assert.True(details.GradedByMe);
        var list = await service.SearchAsync(new SubmissionSearchVm { CompetitionId = c.Id }, judgeId: _judge1);
        Assert.Null(Assert.Single(list.Items).Rating);
        Assert.Empty((await service.SearchAsync(new SubmissionSearchVm { Rating = Rating.BEST }, judgeId: _judge1)).Items);
        Assert.Equal(Rating.BEST, (await service.GetDetailsAsync(s.Id)).Evaluation!.Rating);

        var competition = await db.Competitions.SingleAsync();
        competition.Status = CompetitionStatus.GRADED;
        db.SaveChanges();

        Assert.Equal(Rating.BEST, (await service.GetDetailsAsync(s.Id, _judge1)).Evaluation!.Rating);
        Assert.Equal(Rating.BEST, Assert.Single((await service.SearchAsync(new SubmissionSearchVm { Rating = Rating.BEST }, judgeId: _judge1)).Items).Rating);
    }

    /// <summary>B3 / A2: a judge is locked instead of deleted, and keeps the TEACHER role while on a jury not published yet.</summary>
    [Fact]
    public async Task Judge_LockedInsteadOfDeleted_RoleKeptWhileOnOpenJury()
    {
        using var db = CreateDb();
        AddClosed(db);
        var staff = new StaffService(db, NullLogger<StaffService>.Instance);

        Assert.Equal(["CT2026-09 – City at Night"], await staff.OpenJuriesAsync(_judge2));
        var form = await staff.GetForEditAsync(_judge2);
        form.Role = Role.STAFF;
        var ex = await Assert.ThrowsAsync<BusinessException>(() => staff.UpdateAsync(_judge2, form, _staffAccount));
        Assert.Equal(StaffService.OnJuryMessage(["CT2026-09 – City at Night"]), ex.Message);

        Assert.Equal(StaffDeleteResult.Deactivated, await staff.DeleteAsync(_judge2, _staffAccount));
        Assert.False((await db.Accounts.SingleAsync(a => a.Username == "teacher02")).Active);
    }

    /// <summary>B12: 89.99 and 90 average 89.995: BETTER (BEST starts at 90), although the score shows as 90.00.</summary>
    [Fact]
    public async Task Rating_FromUnroundedAverage()
    {
        using var db = CreateDb();
        var (_, s, cr, te) = AddClosed(db);
        await Grading(db).SaveAsync(s.Id, _judge1, Grade(cr, 89.99m, te, 89.99m));
        await Grading(db).SaveAsync(s.Id, _judge2, Grade(cr, 90m, te, 90m));

        var result = await db.Evaluations.SingleAsync();
        Assert.Equal(89.995m, result.TotalScore);
        Assert.Equal(Rating.BETTER, result.Rating);
        var sheet = await Grading(db).GetScoreSheetAsync(s.Id, new ScoreSheetViewer(RoleNames.Staff, _staff));
        Assert.Equal(90.00m, sheet!.Total);
    }
}
