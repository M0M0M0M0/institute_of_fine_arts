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
            StartDate = Today.AddDays(start).Opens(), EndDate = Today.AddDays(end).Closes(), CreatedBy = _staff.Id, CoverImagePath = "c.jpg",
        };
        c.Status = CompetitionStatusResolver.Resolve(c);
        c.Judges.Add(new CompetitionJudge { JudgeId = _judge.Id, IsChair = true });
        c.Criteria.Add(new CompetitionCriterion { CriterionId = _db.GradingCriteria.Single().Id, WeightPercent = 100m });
        c.Awards.Add(new CompetitionAward { AwardName = "First Prize", Rank = 1, PrizeValue = 100m, Quantity = 1 });
        foreach (var (type, days) in milestones)
        {
            c.Milestones.Add(new CompetitionMilestone { Type = type, Date = type == MilestoneType.GRADING_END ? Today.AddDays(days).Closes() : Today.AddDays(days).Opens(), Title = CompetitionSchedule.Label(type) });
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

    /// <summary>A form with the fixed dates (days from today).</summary>
    private static CompetitionFormVm Form(int announced, int start, int end, int gradingStart, int gradingEnd, int results) => new()
    {
        Title = "Autumn", AnnouncedDate = Today.AddDays(announced), StartDate = Today.AddDays(start), EndDate = Today.AddDays(end),
        GradingStartDate = Today.AddDays(gradingStart), GradingEndDate = Today.AddDays(gradingEnd), ResultsDate = Today.AddDays(results),
    };

    // ------------------------------------------------------------------ form

    /// <summary>The six fixed dates and an own milestone anywhere between them are saved and shown in date order.</summary>
    [Fact]
    public async Task Create_WholeSchedule()
    {
        var form = Form(2, 5, 10, 11, 11, 12);
        form.Milestones = [new() { Date = Today.AddDays(7), Title = "Workshop" }, new() { Date = Today.AddDays(20), Title = "Award ceremony" }];
        var id = await Competitions().CreateAsync(form, _staff.Id);

        var c = await _db.Competitions.Include(x => x.Milestones).SingleAsync(x => x.Id == id);
        Assert.Equal(new CompetitionSchedule(Today.AddDays(2).Opens(), Today.AddDays(11).Opens(), Today.AddDays(11).Closes(), Today.AddDays(12).Opens()), CompetitionSchedule.Of(c.Milestones));
        Assert.Equal(["Competition announced", CompetitionTimeline.OpenTitle, "Workshop", CompetitionTimeline.CloseTitle, "Grading starts", "Grading ends",
            "Results announcement", "Award ceremony"], CompetitionTimeline.Of(c, Today.Noon()).Select(t => t.Title));
        // Announced later: nobody is told yet
        Assert.Empty(_db.Notifications);
    }

    /// <summary>Every fixed date is required.</summary>
    [Theory]
    [InlineData(nameof(CompetitionFormVm.AnnouncedDate), CompetitionFormVm.AnnouncedRequiredMessage)]
    [InlineData(nameof(CompetitionFormVm.GradingStartDate), CompetitionFormVm.GradingStartRequiredMessage)]
    [InlineData(nameof(CompetitionFormVm.GradingEndDate), CompetitionFormVm.GradingEndRequiredMessage)]
    [InlineData(nameof(CompetitionFormVm.ResultsDate), CompetitionFormVm.ResultsRequiredMessage)]
    public async Task Create_MissingDate_Refused(string field, string message)
    {
        var form = Form(2, 5, 10, 11, 12, 13);
        typeof(CompetitionFormVm).GetProperty(field)!.SetValue(form, null);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(form, _staff.Id));
        Assert.Equal((message, field), (ex.Message, ex.Field));
        Assert.Empty(_db.Competitions);
    }

    /// <summary>announced ≤ open &lt; close ≤ grading starts &lt; grading ends ≤ results; the error is on the date that breaks it.</summary>
    [Theory]
    [InlineData(6, 11, 12, 13, nameof(CompetitionFormVm.AnnouncedDate), CompetitionService.AnnouncedAfterStartMessage)]
    [InlineData(2, 10, 12, 13, nameof(CompetitionFormVm.GradingStartDate), CompetitionService.GradingStartMessage)]
    [InlineData(2, 12, 11, 13, nameof(CompetitionFormVm.GradingEndDate), CompetitionService.GradingEndMessage)]
    [InlineData(2, 11, 12, 12, nameof(CompetitionFormVm.ResultsDate), CompetitionService.ResultsMessage)]
    public async Task Create_WrongOrder_Refused(int announced, int gradingStart, int gradingEnd, int results, string field, string message)
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(
            () => Competitions().CreateAsync(Form(announced, 5, 10, gradingStart, gradingEnd, results), _staff.Id));
        Assert.Equal((message, field), (ex.Message, ex.Field));
        Assert.Empty(_db.Competitions);
    }

    /// <summary>Edit: a public competition cannot be hidden again, a passed day cannot be chosen, and a moved deadline must keep the order.</summary>
    [Fact]
    public async Task Update_Rules()
    {
        async Task<string> Refused(Competition c, CompetitionFormVm form)
            => (await Assert.ThrowsAsync<BusinessException>(() => Competitions().UpdateAsync(c.Id, form))).Message;

        var open = Add(5, 10);
        Assert.Equal(CompetitionService.AlreadyPublicMessage, await Refused(open, Form(3, 5, 10, 11, 12, 13)));
        _db.ChangeTracker.Clear();

        var closed = Add(-20, -5);
        Assert.Equal(CompetitionService.TooSoonMessage, await Refused(closed, Form(-30, -20, -5, -4, -1, 3)));
        Assert.Equal(CompetitionService.TooSoonMessage, await Refused(closed, Form(-30, -20, -5, -4, -3, -2)));
        _db.ChangeTracker.Clear();

        var running = Add(-2, 3);
        Assert.Equal(CompetitionService.GradingStartMessage, await Refused(running, Form(-30, -2, 8, 4, 12, 13)));
        _db.ChangeTracker.Clear();
        // Its own milestones too: a new one is today or later
        var form = Form(-30, -2, 3, 4, 12, 13);
        form.Milestones = [new() { Date = Today.AddDays(-1), Title = "Workshop" }];
        Assert.Equal(CompetitionService.TooSoonMessage, await Refused(running, form));
    }

    /// <summary>A competition made before the dates were required: the form suggests how it worked until now.</summary>
    [Fact]
    public async Task Edit_OlderCompetition_Suggestions()
    {
        var c = Add(-20, -5);
        var form = await Competitions().GetForEditAsync(c.Id);
        Assert.Equal((DateOnly.FromDateTime(c.CreatedAt), c.EndDate.AddDays(1).Day(), null, null),
            (form.AnnouncedDate, form.GradingStartDate, form.GradingEndDate, form.ResultsDate));
    }

    /// <summary>Once an entry is graded, grading cannot be moved to a later start; its end can be moved later.</summary>
    [Fact]
    public async Task Update_AfterFirstGrade()
    {
        var c = Add(-20, -5, (MilestoneType.GRADING_START, -4), (MilestoneType.GRADING_END, 0));
        await GradeAsync(c);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().UpdateAsync(c.Id, Form(-30, -20, -5, 2, 9, 10)));
        Assert.Equal(CompetitionService.GradingStartedMessage, ex.Message);

        _db.ChangeTracker.Clear();
        var changes = await Competitions().UpdateAsync(c.Id, Form(-30, -20, -5, -4, 4, 5));
        Assert.Contains(changes, x => x.StartsWith("Milestone changed:") && x.EndsWith("Grading ends"));
        Assert.Contains(changes, x => x.StartsWith("Milestone added:") && x.EndsWith("Results announcement"));
        Assert.DoesNotContain(changes, x => x.Contains("Grading starts"));
        Assert.Equal(Today.AddDays(4).Closes(), (await CompetitionSchedule.LoadAsync(_db, c.Id)).GradingEnd);
    }

    // ------------------------------------------------------------------ times

    /// <summary>Everything on one day with times: saved to the minute, in order, and shown again on the edit form.</summary>
    [Fact]
    public async Task Times_OneDay_SavedAndShownAgain()
    {
        var form = Form(1, 1, 1, 1, 1, 1);
        form.StartTime = new(8, 0);
        form.EndTime = new(16, 30);
        form.GradingStartTime = new(16, 30);
        form.GradingEndTime = new(17, 0);
        form.ResultsTime = new(17, 0);
        var id = await Competitions().CreateAsync(form, _staff.Id);

        var day = Today.AddDays(1);
        var c = await _db.Competitions.Include(x => x.Milestones).SingleAsync(x => x.Id == id);
        Assert.Equal((day.ToDateTime(new(8, 0)), day.ToDateTime(new(16, 30))), (c.StartDate, c.EndDate));
        Assert.Equal(new CompetitionSchedule(day.Opens(), day.ToDateTime(new(16, 30)), day.ToDateTime(new(17, 0)), day.ToDateTime(new(17, 0))), CompetitionSchedule.Of(c.Milestones));
        Assert.Equal(["Competition announced", CompetitionTimeline.OpenTitle, CompetitionTimeline.CloseTitle, "Grading starts", "Grading ends", "Results announcement"],
            CompetitionTimeline.Of(c, DateTimeHelper.Now).Select(t => t.Title));

        var edit = await Competitions().GetForEditAsync(id);
        Assert.Equal((null, new TimeOnly(8, 0), new TimeOnly(16, 30)), (edit.AnnouncedTime, edit.StartTime, edit.EndTime));
        Assert.Equal((new TimeOnly(16, 30), new TimeOnly(17, 0), new TimeOnly(17, 0)), (edit.GradingStartTime, edit.GradingEndTime, edit.ResultsTime));
        // Saved again without a change: nothing to write in the history
        Assert.Empty(await Competitions().UpdateAsync(id, edit));
    }

    /// <summary>The time breaks the order even on the same day; the error is on that date.</summary>
    [Fact]
    public async Task Times_WrongOrder_Refused()
    {
        var form = Form(1, 1, 2, 2, 3, 4);
        form.EndTime = new(16, 30);   // grading starts at 00:00 of that day, before submissions close
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(form, _staff.Id));
        Assert.Equal((CompetitionService.GradingStartMessage, nameof(form.GradingStartDate)), (ex.Message, ex.Field));

        form.EndDate = form.StartDate;
        form.StartTime = form.EndTime;
        Assert.Equal(CompetitionFormVm.EndBeforeStartMessage, (await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(form, _staff.Id))).Message);
    }

    /// <summary>Announced and opened today without a time: public at once, and the students are told by the form, not again by the job.</summary>
    [Fact]
    public async Task Today_PublicAtOnce()
    {
        var id = await Competitions().CreateAsync(Form(0, 0, 3, 4, 5, 6), _staff.Id);
        Assert.Equal(CompetitionStatus.ONGOING, (await _db.Competitions.SingleAsync(c => c.Id == id)).Status);
        Assert.Single(_db.Notifications, n => n.Title == NotificationService.NewCompetitionTitle);
        Assert.Equal(0, (await Schedule.RunAsync()).Announced);
    }

    /// <summary>Announced a few minutes after it was saved: the job tells the students at that time, although it is new.</summary>
    [Fact]
    public async Task AnnouncedSoonAfterCreated_StudentsTold()
    {
        var c = Add(5, 10, (MilestoneType.ANNOUNCED, 1));
        c.CreatedAt = DateTimeHelper.Now;
        c.Milestones.Single().Date = c.CreatedAt.AddMinutes(2);
        _db.SaveChanges();
        Assert.Equal(0, (await Schedule.RunAsync(c.CreatedAt.AddMinutes(1))).Announced);
        Assert.Equal(1, (await Schedule.RunAsync(c.CreatedAt.AddMinutes(2))).Announced);
    }

    /// <summary>Submissions cannot close at a time that has already passed.</summary>
    [Fact]
    public async Task ClosePassed_Refused()
    {
        var form = Form(0, 0, 0, 1, 2, 3);
        form.EndTime = new(0, 1);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Competitions().CreateAsync(form, _staff.Id));
        Assert.Equal((CompetitionService.ClosePassedMessage, nameof(form.EndDate)), (ex.Message, ex.Field));
    }

    /// <summary>
    /// BR-29: the staff can untick "publish automatically": the results date then publishes nothing and tells nobody, the
    /// competition waits for "Publish results"; ticked again, it publishes at the next run.
    /// </summary>
    [Fact]
    public async Task AutoPublishOff_ResultsWaitForTheStaff()
    {
        var c = Add(-20, -2, (MilestoneType.RESULTS, -1));
        await GradeAsync(c);
        c.AutoPublish = false;
        _db.SaveChanges();

        var run = await Schedule.RunAsync(DateTimeHelper.Now);
        Assert.Equal((0, 0), (run.Published, run.NotReady));
        Assert.NotEqual(CompetitionStatus.GRADED, _db.Competitions.AsNoTracking().Single(x => x.Id == c.Id).Status);
        // A later results date is not waited for either
        var later = Today.AddDays(1).ToDateTime(new(10, 0));
        c.Milestones.Single(m => m.Type == MilestoneType.RESULTS).Date = later;
        _db.SaveChanges();
        Assert.NotEqual(later, await Schedule.NextMomentAsync(DateTimeHelper.Now));

        c.Milestones.Single(m => m.Type == MilestoneType.RESULTS).Date = DateTimeHelper.Now.AddMinutes(-1);

        c.AutoPublish = true;
        _db.SaveChanges();
        Assert.Equal(1, (await Schedule.RunAsync(DateTimeHelper.Now)).Published);
    }

    /// <summary>Status and automatic publishing follow the minute, not the day.</summary>
    [Fact]
    public async Task Times_StatusAndResults_ToTheMinute()
    {
        var c = Add(-20, -1, (MilestoneType.RESULTS, 1));
        await GradeAsync(c);
        var due = Today.AddDays(1).ToDateTime(new(16, 45));
        c.Milestones.Single().Date = due;
        _db.SaveChanges();
        Assert.Equal(due, await Schedule.NextMomentAsync(DateTimeHelper.Now));
        Assert.Equal(0, (await Schedule.RunAsync(due.AddSeconds(-1))).Published);
        Assert.Equal(1, (await Schedule.RunAsync(due)).Published);
        // Published: nothing is waited for any more
        Assert.Null(await Schedule.NextMomentAsync(DateTimeHelper.Now));

        var open = new Competition { StartDate = due, EndDate = due.AddMinutes(10) };
        Assert.Equal(CompetitionStatus.UPCOMING, CompetitionStatusResolver.Resolve(open, due.AddSeconds(-1)));
        Assert.Equal(CompetitionStatus.ONGOING, CompetitionStatusResolver.Resolve(open, due));
        Assert.Equal(CompetitionStatus.ONGOING, CompetitionStatusResolver.Resolve(open, due.AddMinutes(10)));
        Assert.Equal(CompetitionStatus.CLOSED, CompetitionStatusResolver.Resolve(open, due.AddMinutes(10).AddSeconds(1)));
    }

    // ------------------------------------------------------------------ announcement

    /// <summary>Before the announcement nobody but the staff and the jury sees the competition; from it, everyone sees all its details.</summary>
    [Fact]
    public async Task Announced_Hidden_Then_Details()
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

        // Announced: listed with its description, rules and awards before submissions open (assignment: students see
        // the upcoming competitions with their awards, details and conditions)
        c.Milestones.Single().Date = Today.Opens();
        _db.SaveChanges();
        Assert.Single((await site.GetHomeAsync()).Upcoming);
        var details = await site.GetCompetitionDetailsAsync(c.Id);
        Assert.Equal("Secret theme", details.Description);
        Assert.Equal("Secret rules", details.Rules);
        Assert.Single(details.Awards);
        Assert.Equal(1, (await site.SearchCompetitionsAsync(new PublicCompetitionSearchVm())).Items.Single().AwardCount);
        Assert.Equal("Secret theme", (await new ArtworkCatalogService(_db).GetShowcaseAsync()).Open.Single().Description);
        Assert.Single((await student.GetDetailsAsync(c.Id, _student.Id)).Awards);
        var api = await PublicAndSubmissionQueries.CompetitionAsync(_db, c.Id);
        Assert.NotNull(api.Conditions);
        Assert.Single(api.Awards);
        Assert.NotNull(await images.GetCompetitionCoverAsync(c.Id));
    }

    /// <summary>The students are told on the day of the announcement, once, and not before.</summary>
    [Fact]
    public async Task Announced_StudentsToldOnce()
    {
        var c = Add(5, 10, (MilestoneType.ANNOUNCED, 2));
        Assert.Equal(0, (await Schedule.RunAsync()).Announced);
        Assert.Equal(1, (await Schedule.RunAsync(Today.AddDays(2).Noon())).Announced);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(3).Noon())).Announced);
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
        c.Milestones.Single().Date = Today.AddDays(-1).Closes();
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

        Assert.Equal(2, (await Schedule.RunAsync(Today.AddDays(2).Noon())).Reminders);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(2).Noon())).Reminders);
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

        Assert.Equal(1, (await Schedule.RunAsync(Today.AddDays(1).Noon())).Published);
        Assert.Equal((CompetitionStatus.GRADED, (long?)null), (c.Status, c.PublishedBy));
        Assert.Equal(_staff.Id, _db.AwardsIssued.Single().IssuedBy);
        Assert.Contains(_db.Notifications, n => n.AccountId == _student.AccountId && n.Title == NotificationService.ResultsPublishedTitle);
        // The winner is told about the award too (BR-53), once
        Assert.Single(_db.Notifications, n => n.AccountId == _student.AccountId && n.Title == NotificationService.AwardIssuedTitle);
        Assert.Equal(0, (await Schedule.RunAsync(Today.AddDays(1).Noon())).Published);

        // The planned day is replaced by the real one on the timeline
        Assert.DoesNotContain(CompetitionTimeline.Of(c, Today.Noon()), t => t.Title == "Results announcement");
        Assert.Contains(CompetitionTimeline.Of(c, Today.Noon()), t => t.Title == CompetitionTimeline.PublishedTitle);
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

    /// <summary>Everything graded and equal scores beyond the quantity: the staff are told once, before publishing.</summary>
    [Fact]
    public async Task Ties_StaffToldOnce_BeforePublishing()
    {
        // Closed, results in 5 days, two entries with the same score for one First Prize
        var c = Add(-20, -3, (MilestoneType.GRADING_START, -2), (MilestoneType.GRADING_END, 4), (MilestoneType.RESULTS, 5));
        var other = new StudentProfile
        {
            StudentCode = "HV0099", EnrollmentDate = new DateOnly(2025, 9, 1), CourseName = "Painting",
            Account = new Account { Username = "student99", FullName = "Other", Email = "o@ifa.local", Role = Role.STUDENT, PasswordHash = "x" },
        };
        c.Submissions.Add(new Submission
        {
            Student = other, Title = "Rain", ImagePath = "q.jpg", OriginalFileName = "q.jpg", FileSize = 1, TextContent = "x",
            Description = "x", SubmittedAt = Today.AddDays(-10).ToDateTime(new TimeOnly(9, 0)),
        });
        _db.SaveChanges();
        List<Notification> Told() => _db.Notifications.Where(n => n.Title == ScheduleService.TiesTitle).ToList();
        Task Grade(string title) => Grading.SaveAsync(c.Submissions.Single(s => s.Title == title).Id, _judge.Id, new EvaluationFormVm
        {
            PositivePoints = "Nice", Scores = [new CriterionScoreVm { CompetitionCriterionId = c.Criteria.Single().Id, Score = 91m }],
        });

        await Grade("Leaves");
        await Schedule.RunAsync();
        Assert.Empty(Told());   // not every entry graded yet
        await Grade("Rain");
        await Schedule.RunAsync();
        await Schedule.RunAsync();

        var row = Assert.Single(Told());
        Assert.Equal(_staff.AccountId, row.AccountId);
        Assert.Contains("\"First Prize\" goes to 2 winners instead of 1 ($100.00 more in prizes).", row.Message);
        Assert.Contains("published automatically on", row.Message);
        Assert.NotEqual(CompetitionStatus.GRADED, c.Status);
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
        c.Milestones.Single(m => m.Type == MilestoneType.GRADING_END).Date = Today.Closes();
        _db.SaveChanges();
        await GradeAsync(c);
        c.Milestones.Single(m => m.Type == MilestoneType.GRADING_END).Date = Today.AddDays(-1).Closes();
        _db.SaveChanges();
        Assert.Equal(1, (await Schedule.RunAsync()).Published);

        var changes = await new ResultCorrectionService(_db, _notifications, NullLogger<ResultCorrectionService>.Instance).ReopenAsync(c.Id, "Wrong scores", _staff.Id);

        Assert.Equal(2, changes.Count(x => x.StartsWith("Milestone removed:")));
        Assert.Equal([MilestoneType.GRADING_START], _db.CompetitionMilestones.Select(m => m.Type).ToList());
        Assert.Equal(0, (await Schedule.RunAsync()).Published);
        Assert.True((await Grading.GetPageAsync(c.Submissions.Single().Id, _judge.Id)).CanEvaluate);
    }
}
