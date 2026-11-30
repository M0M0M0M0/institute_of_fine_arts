using InstituteOfFineArts.Web.Controllers.Api.Dto;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Public;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using InstituteOfFineArts.Web.ViewModels.Staff.Evaluations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// Typed milestones of the timeline (BR-29, TC-M05-13..15): their order on the form, what is hidden before the announcement,
/// the grading dates, the automatic publishing with its messages, and the reopening of the results.
/// </summary>
public class CompetitionScheduleTests : IDisposable
{
    private static readonly DateOnly Today = DateTimeHelper.Today;

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)).Options);

    /// <summary>The real notifications (bell rows only), so "told once" is checked on stored rows.</summary>
    private readonly NotificationService _notifications;

    private readonly StaffProfile _staff = Profile("staff01", Role.STAFF, "NV0001");
    private readonly StaffProfile _judge = Profile("teacher01", Role.TEACHER, "NV0002");
    private readonly StaffProfile _other = Profile("teacher02", Role.TEACHER, "NV0003");
    private readonly StudentProfile _student = new()
    {
        StudentCode = "HV0001", EnrollmentDate = new DateOnly(2025, 9, 1), CourseName = "Painting", EnrollmentStatus = EnrollmentStatus.STUDYING,
        Account = new Account { Username = "student01", FullName = "An", Email = "an@ifa.local", Role = Role.STUDENT, PasswordHash = "x" },
    };

    public CompetitionScheduleTests()
    {
        _notifications = new NotificationService(_db, NullLogger<NotificationService>.Instance);
        _db.AddRange(_staff, _judge, _other, _student);
        _db.GradingCriteria.Add(new GradingCriterion { Name = "Technique" });
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static StaffProfile Profile(string user, Role role, string code) => new()
    {
        StaffCode = code, JoinedDate = new DateOnly(2024, 1, 1),
        Account = new Account { Username = user, FullName = user, Email = user + "@ifa.local", Role = role, PasswordHash = "x" },
    };

    /// <summary>A competition with a jury of one, one criterion, one award, one entry once it has started, and milestones.</summary>
    private Competition Add(int start, int end, params (MilestoneType Type, int Days)[] milestones)
    {
        var c = new Competition
        {
            Code = "CT" + Guid.NewGuid().ToString("N")[..8], Title = "Autumn", Description = "Secret theme", Rules = "Secret rules",
            StartDate = Today.AddDays(start), EndDate = Today.AddDays(end), CreatedBy = _staff.Id, CoverImagePath = "c.jpg",
        };
        c.Status = CompetitionStatusResolver.Resolve(c);
        c.Judges.Add(new CompetitionJudge { JudgeId = _judge.Id, IsChair = true });
        c.Criteria.Add(new CompetitionCriterion { CriterionId = _db.GradingCriteria.Single().Id, WeightPercent = 100m });
        c.Awards.Add(new CompetitionAward { AwardName = "First Prize", Rank = 1, PrizeValue = 100m, Quantity = 1 });
        foreach (var (type, days) in milestones)
        {
            c.Milestones.Add(new CompetitionMilestone { Type = type, Date = Today.AddDays(days), Title = CompetitionSchedule.Label(type) });
        }
        if (start <= 0)
        {
            c.Submissions.Add(new Submission
            {
                StudentId = _student.Id, Title = "Leaves", ImagePath = "p.jpg", OriginalFileName = "p.jpg", FileSize = 1, TextContent = "x",
                Description = "x", SubmittedAt = Today.AddDays(start).ToDateTime(new TimeOnly(9, 0)),
            });
        }
        _db.Competitions.Add(c);
        _db.SaveChanges();
        // Older than "just created" (the form tells the students itself)
        c.CreatedAt = DateTimeHelper.Now.AddDays(-30);
        _db.SaveChanges();
        return c;
    }

    private CompetitionService Competitions(INotificationService? notifications = null)
        => new(_db, new Mock<IFileStorageService>().Object, NullLogger<CompetitionService>.Instance, notifications ?? _notifications);

    private EvaluationService Grading => new(_db, NullLogger<EvaluationService>.Instance);

    private CompetitionResultService Results => new(_db, NullLogger<CompetitionResultService>.Instance, _notifications);

    private ScheduleService Schedule => new(_db, Results, _notifications, NullLogger<ScheduleService>.Instance);

    private Task GradeAsync(Competition c) => Grading.SaveAsync(c.Submissions.Single().Id, _judge.Id, new EvaluationFormVm
    {
        PositivePoints = "Nice", Scores = [new CriterionScoreVm { CompetitionCriterionId = c.Criteria.Single().Id, Score = 91m }],
    });

    private static CompetitionFormVm Form(int start, int end, params CompetitionMilestoneRowVm[] rows) => new()
    {
        Title = "Autumn", StartDate = Today.AddDays(start), EndDate = Today.AddDays(end), Milestones = rows.ToList(),
    };

    private static CompetitionMilestoneRowVm Row(MilestoneType type, int days, long id = 0, string? title = null)
        => new() { Id = id, Type = type, Date = Today.AddDays(days), Title = title };

    // ------------------------------------------------------------------ form

    /// <summary>The whole schedule in order is saved; the title comes from the type, not from the browser.</summary>
    [Fact]
    public async Task Create_WholeSchedule()
    {
        var id = await Competitions().CreateAsync(Form(5, 10, Row(MilestoneType.ANNOUNCED, 2, title: "Forged"), Row(MilestoneType.GRADING_START, 11),
            Row(MilestoneType.GRADING_END, 11), Row(MilestoneType.RESULTS, 12), Row(MilestoneType.OTHER, 20, title: "Award ceremony")), _staff.Id);

        var c = await _db.Competitions.Include(x => x.Milestones).SingleAsync(x => x.Id == id);
        Assert.Equal(new CompetitionSchedule(Today.AddDays(2), Today.AddDays(11), Today.AddDays(11), Today.AddDays(12)), CompetitionSchedule.Of(c.Milestones));
        Assert.Equal(["Competition announced", CompetitionTimeline.OpenTitle, CompetitionTimeline.CloseTitle, "Grading starts", "Grading ends",
            "Results announcement", "Award ceremony"], CompetitionTimeline.Of(c, Today).Select(t => t.Title));
        // Announced later: nobody is told yet
        Assert.Empty(_db.Notifications);
    }

    /// <summary>announced ≤ open ≤ close &lt; grading starts ≤ grading ends &lt; results; the error is on the date of the row.</summary>
    [Theory]
    [InlineData(MilestoneType.ANNOUNCED, 6, CompetitionService.AnnouncedAfterStartMessage)]
    [InlineData(MilestoneType.GRADING_START, 10, CompetitionService.GradingStartMessage)]
    [InlineData(MilestoneType.GRADING_END, 10, CompetitionService.GradingEndMessage)]
    [InlineData(MilestoneType.RESULTS, 10, CompetitionService.ResultsMessage)]
    public async Task Create_WrongOrder_Refused(MilestoneType type, int days, string message)
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(Form(5, 10, Row(MilestoneType.OTHER, 1, title: "x"), Row(type, days)), _staff.Id));
        Assert.Equal((message, "Milestones[1].Date"), (ex.Message, ex.Field));
        Assert.Empty(_db.Competitions);
    }

    /// <summary>Grading ends before it starts, results on the last day of grading, and a type used twice are refused.</summary>
    [Fact]
    public async Task Create_WrongPairs_Refused()
    {
        async Task<string> Refused(params CompetitionMilestoneRowVm[] rows)
            => (await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(Form(5, 10, rows), _staff.Id))).Message;

        Assert.Equal(CompetitionService.GradingEndMessage, await Refused(Row(MilestoneType.GRADING_START, 14), Row(MilestoneType.GRADING_END, 13)));
        Assert.Equal(CompetitionService.ResultsMessage, await Refused(Row(MilestoneType.GRADING_END, 14), Row(MilestoneType.RESULTS, 14)));
        Assert.Equal(CompetitionService.MilestoneOnceMessage, await Refused(Row(MilestoneType.RESULTS, 14), Row(MilestoneType.RESULTS, 15)));
        Assert.Equal(CompetitionService.MilestoneTypeMessage, await Refused(Row((MilestoneType)99, 14)));
    }

    /// <summary>Edit: a public competition cannot be hidden again, a passed day cannot be chosen, and a moved end date must keep the order.</summary>
    [Fact]
    public async Task Update_Rules()
    {
        async Task<string> Refused(Competition c, params CompetitionMilestoneRowVm[] rows)
            => (await Assert.ThrowsAsync<BusinessException>(() => Competitions().UpdateAsync(c.Id,
                Form(c.StartDate.DayNumber - Today.DayNumber, c.EndDate.DayNumber - Today.DayNumber, rows)))).Message;

        var open = Add(5, 10);
        Assert.Equal(CompetitionService.AlreadyPublicMessage, await Refused(open, Row(MilestoneType.ANNOUNCED, 3)));
        _db.ChangeTracker.Clear();

        var closed = Add(-20, -5);
        Assert.Equal(CompetitionService.MilestoneInPastMessage, await Refused(closed, Row(MilestoneType.GRADING_END, -1)));
        Assert.Equal(CompetitionService.MilestoneInPastMessage, await Refused(closed, Row(MilestoneType.RESULTS, -1)));
        _db.ChangeTracker.Clear();

        // The dates not on the form count too: the deadline cannot be moved past the results
        var running = Add(-2, 3, (MilestoneType.RESULTS, 6));
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().UpdateAsync(running.Id, Form(-2, 8)));
        Assert.Equal(CompetitionService.ResultsMessage, ex.Message);
    }

    /// <summary>Once an entry is graded, grading cannot be moved to a later start; its end can be moved later.</summary>
    [Fact]
    public async Task Update_AfterFirstGrade()
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_END, 0));
        await GradeAsync(c);
        var end = c.Milestones.Single();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().UpdateAsync(c.Id,
            Form(-20, -5, Row(MilestoneType.GRADING_END, 9, end.Id), Row(MilestoneType.GRADING_START, 2))));
        Assert.Equal(CompetitionService.GradingStartedMessage, ex.Message);

        _db.ChangeTracker.Clear();
        var changes = await Competitions().UpdateAsync(c.Id, Form(-20, -5, Row(MilestoneType.GRADING_END, 4, end.Id)));
        Assert.Contains(changes, x => x.StartsWith("Milestone changed:") && x.EndsWith("Grading ends"));
        Assert.Equal(Today.AddDays(4), (await CompetitionSchedule.LoadAsync(_db, c.Id)).GradingEnd);
    }

    // ------------------------------------------------------------------ announcement

    /// <summary>Before the announcement nobody but the staff and the jury sees the competition; afterwards only its name and dates until it opens.</summary>
    [Fact]
    public async Task Announced_Hidden_Then_Teaser_Then_Details()
    {
        var c = Add(5, 10, (MilestoneType.ANNOUNCED, 2));
        var site = new PublicSiteService(_db);
        var student = new StudentCompetitionService(_db);
        var images = new ImageAccessService(_db, Microsoft.Extensions.Options.Options.Create(new InstituteOfFineArts.Web.Infrastructure.FileStorage.UploadOptions()));

        Assert.Empty((await site.GetHomeAsync()).Upcoming);
        Assert.Empty((await site.SearchCompetitionsAsync(new PublicCompetitionSearchVm())).Items);
        Assert.Empty(await student.GetOpenCompetitionsAsync(_student.Id));
        Assert.Empty(await PublicAndSubmissionQueries.CompetitionsAsync(_db));
        Assert.Empty((await new ArtworkCatalogService(_db).GetShowcaseAsync()).Open);
        Assert.Null(await images.GetCompetitionCoverAsync(c.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => site.GetCompetitionDetailsAsync(c.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => student.GetDetailsAsync(c.Id, _student.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => PublicAndSubmissionQueries.CompetitionAsync(_db, c.Id));

        // Staff, and teachers on the jury; another teacher does not
        Assert.Single((await Competitions().SearchAsync(new CompetitionSearchVm())).Items);
        Assert.Single((await Competitions().SearchAsync(new CompetitionSearchVm(), judgeId: _judge.Id)).Items);
        Assert.Empty((await Competitions().SearchAsync(new CompetitionSearchVm(), judgeId: _other.Id)).Items);
        Assert.Equal("Secret theme", (await Competitions().GetDetailsAsync(c.Id, _judge.Id)).Description);
        await Assert.ThrowsAsync<NotFoundException>(() => Competitions().GetDetailsAsync(c.Id, _other.Id));

        // Announced: listed, but no description, rules or awards before submissions open
        c.Milestones.Single().Date = Today;
        _db.SaveChanges();
        Assert.Single((await site.GetHomeAsync()).Upcoming);
        var details = await site.GetCompetitionDetailsAsync(c.Id);
        Assert.True(details.DetailsHidden);
        Assert.Null(details.Description);
        Assert.Null(details.Rules);
        Assert.Empty(details.Awards);
        Assert.Equal(0, (await site.SearchCompetitionsAsync(new PublicCompetitionSearchVm())).Items.Single().AwardCount);
        Assert.Null((await new ArtworkCatalogService(_db).GetShowcaseAsync()).Open.Single().Description);
        Assert.Empty((await student.GetDetailsAsync(c.Id, _student.Id)).Awards);
        var api = await PublicAndSubmissionQueries.CompetitionAsync(_db, c.Id);
        Assert.True(api.DetailsHidden);
        Assert.Null(api.Conditions);
        Assert.NotNull(await images.GetCompetitionCoverAsync(c.Id));

        // Submissions open: everything
        c.StartDate = Today;
        _db.SaveChanges();
        details = await site.GetCompetitionDetailsAsync(c.Id);
        Assert.False(details.DetailsHidden);
        Assert.Equal("Secret rules", details.Rules);
        Assert.Single(details.Awards);
    }

    /// <summary>The students are told on the day of the announcement, once, and not before.</summary>
    [Fact]
    public async Task Announced_StudentsToldOnce()
    {
        var c = Add(5, 10, (MilestoneType.ANNOUNCED, 2));
        Assert.Equal(0, (await Schedule.RunAsync()).Announced);
        Assert.Equal(1, (await Schedule.RunAsync(Today.AddDays(2))).Announced);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(3))).Announced);
        var told = Assert.Single(_db.Notifications);
        Assert.Equal((_student.AccountId, NotificationService.NewCompetitionTitle, NotificationService.CompetitionLink(c.Id)), (told.AccountId, told.Title, told.Link));
    }

    // ------------------------------------------------------------------ grading dates

    /// <summary>The jury grades only between "grading starts" and "grading ends" (both days included); the page tells why not.</summary>
    [Theory]
    [InlineData(1, 5, false)]
    [InlineData(0, 5, true)]
    [InlineData(-2, 0, true)]
    [InlineData(-3, -1, false)]
    public async Task Grading_OnlyInsideTheDates(int from, int to, bool allowed)
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_START, from), (MilestoneType.GRADING_END, to));
        var page = await Grading.GetPageAsync(c.Submissions.Single().Id, _judge.Id);
        Assert.Equal(allowed, page.CanEvaluate);

        if (allowed)
        {
            await GradeAsync(c);
            Assert.Single(_db.JudgeEvaluations);
            return;
        }
        var ex = await Assert.ThrowsAsync<BusinessException>(() => GradeAsync(c));
        Assert.Equal(page.ReadOnlyReason, ex.Message);
        Assert.StartsWith(from > 0 ? "Grading starts on" : "Grading ended on", ex.Message);
        Assert.Empty(_db.JudgeEvaluations);
    }

    /// <summary>A grade cannot be deleted after grading ended.</summary>
    [Fact]
    public async Task Grading_DeleteAfterEnd_Refused()
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_END, 0));
        await GradeAsync(c);
        c.Milestones.Single().Date = Today.AddDays(-1);
        _db.SaveChanges();

        var id = c.Submissions.Single().Id;
        Assert.False((await Grading.GetPageAsync(id, _judge.Id)).CanDelete);
        await Assert.ThrowsAsync<BusinessException>(() => Grading.DeleteAsync(id, _judge.Id));
    }

    /// <summary>The judge with entries left is reminded the day before, then told with the staff when it ended – each once.</summary>
    [Fact]
    public async Task Grading_RemindedAndTold()
    {
        Add(-20, -5, (MilestoneType.GRADING_END, 1));
        Assert.Equal(1, (await Schedule.RunAsync()).Reminders);
        Assert.Equal(0, (await Schedule.RunAsync()).Reminders);
        Assert.Equal((_judge.AccountId, ScheduleService.GradingReminderTitle), _db.Notifications.Select(n => ValueTuple.Create(n.AccountId, n.Title)).Single());

        Assert.Equal(2, (await Schedule.RunAsync(Today.AddDays(2))).Reminders);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(2))).Reminders);
        Assert.Equal([_staff.AccountId, _judge.AccountId],
            _db.Notifications.Where(n => n.Title == ScheduleService.GradingEndedTitle).Select(n => n.AccountId).OrderBy(x => x).ToList());
    }

    /// <summary>Nobody is told when every entry is graded.</summary>
    [Fact]
    public async Task Grading_Finished_NobodyTold()
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_END, 1));
        await GradeAsync(c);
        Assert.Equal(0, (await Schedule.RunAsync()).Reminders);
        Assert.Empty(_db.Notifications);
    }

    // ------------------------------------------------------------------ results

    /// <summary>On the day: graded entries → published, awards given, students told, no publisher; before the day nothing happens.</summary>
    [Fact]
    public async Task Results_PublishedOnTheDay()
    {
        var c = Add(-20, -5, (MilestoneType.RESULTS, 1));
        await GradeAsync(c);
        Assert.Equal(0, (await Schedule.RunAsync()).Published);

        Assert.Equal(1, (await Schedule.RunAsync(Today.AddDays(1))).Published);
        Assert.Equal((CompetitionStatus.GRADED, (long?)null), (c.Status, c.PublishedBy));
        Assert.Equal(_staff.Id, _db.AwardsIssued.Single().IssuedBy);
        Assert.Contains(_db.Notifications, n => n.AccountId == _student.AccountId && n.Title == NotificationService.ResultsPublishedTitle);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(1))).Published);

        // The planned day is replaced by the real one on the timeline
        Assert.DoesNotContain(CompetitionTimeline.Of(c, Today), t => t.Title == "Results announcement");
        Assert.Contains(CompetitionTimeline.Of(c, Today), t => t.Title == CompetitionTimeline.PublishedTitle);
    }

    /// <summary>Not every entry graded: nothing is published, the staff are told once, and it is published once the grades are in.</summary>
    [Fact]
    public async Task Results_NotReady_ToldOnce_ThenPublished()
    {
        var c = Add(-20, -5, (MilestoneType.RESULTS, 0));
        Assert.Equal(1, (await Schedule.RunAsync()).NotReady);
        await Schedule.RunAsync();
        Assert.Equal(_staff.AccountId, Assert.Single(_db.Notifications, n => n.Title == ScheduleService.ResultsNotReadyTitle).AccountId);
        Assert.Equal(CompetitionStatus.CLOSED, (await _db.Competitions.AsNoTracking().SingleAsync()).Status);

        await GradeAsync(await _db.Competitions.Include(x => x.Submissions).Include(x => x.Criteria).SingleAsync(x => x.Id == c.Id));
        Assert.Equal(1, (await Schedule.RunAsync()).Published);
    }

    /// <summary>The staff may publish before the planned day.</summary>
    [Fact]
    public async Task Results_StaffMayPublishEarlier()
    {
        var c = Add(-20, -5, (MilestoneType.RESULTS, 9));
        await GradeAsync(c);
        await Results.PublishAsync(c.Id, "", _staff.Id);
        Assert.Equal((CompetitionStatus.GRADED, (long?)_staff.Id), (c.Status, c.PublishedBy));
    }

    /// <summary>BR-32: reopening removes "grading ends" and "results", so the jury can grade again and nothing is published at once.</summary>
    [Fact]
    public async Task Reopen_RemovesTheDates()
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_START, -4), (MilestoneType.GRADING_END, -1), (MilestoneType.RESULTS, 0));
        c.Milestones.Single(m => m.Type == MilestoneType.GRADING_END).Date = Today;
        _db.SaveChanges();
        await GradeAsync(c);
        c.Milestones.Single(m => m.Type == MilestoneType.GRADING_END).Date = Today.AddDays(-1);
        _db.SaveChanges();
        Assert.Equal(1, (await Schedule.RunAsync()).Published);

        var changes = await new ResultCorrectionService(_db, _notifications, NullLogger<ResultCorrectionService>.Instance).ReopenAsync(c.Id, "Wrong scores", _staff.Id);

        Assert.Equal(2, changes.Count(x => x.StartsWith("Milestone removed:")));
        Assert.Equal([MilestoneType.GRADING_START], _db.CompetitionMilestones.Select(m => m.Type).ToList());
        Assert.Equal(0, (await Schedule.RunAsync()).Published);
        Assert.True((await Grading.GetPageAsync(c.Submissions.Single().Id, _judge.Id)).CanEvaluate);
    }
}
