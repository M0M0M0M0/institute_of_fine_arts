using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Data.Seed;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Demo;
using InstituteOfFineArts.Web.Infrastructure.FileStorage;
using InstituteOfFineArts.Web.Infrastructure.Live;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Infrastructure;

/// <summary>Runs on its own: these tests move the shared clock of <see cref="DateTimeHelper"/>.</summary>
[CollectionDefinition("DemoClock", DisableParallelization = true)]
public class DemoClockCollection;

/// <summary>Demo mode (Infrastructure/Demo): when it is on, its database, its clock and its sample data.</summary>
[Collection("DemoClock")]
public sealed class DemoModeTests : IDisposable
{
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "ifa-demo-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        DateTimeHelper.DemoShift = TimeSpan.Zero;
        if (Directory.Exists(_contentRoot)) Directory.Delete(_contentRoot, recursive: true);
    }

    private static IConfiguration Config(string? enabled)
        => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [DemoMode.EnabledKey] = enabled }).Build();

    private static IHostEnvironment Env(string name) => Mock.Of<IHostEnvironment>(e => e.EnvironmentName == name);

    [Theory]
    [InlineData("Development", "true", true)]
    [InlineData("Development", null, false)]
    [InlineData("Production", "true", false)]
    public void IsOn_OnlyWhenAskedForInDevelopment(string environment, string? enabled, bool expected)
        => Assert.Equal(expected, DemoMode.IsOn(Config(enabled), Env(environment)));

    [Fact]
    public void Connection_PointsToTheDemoDatabase()
    {
        var demo = DemoMode.DemoConnection("Server=localhost,1433;Database=IFA_DB;User Id=sa;Password=x;TrustServerCertificate=True");
        Assert.Contains("IFA_DEMO", demo);
        Assert.DoesNotContain("IFA_DB", demo);
    }

    [Fact]
    public async Task Clock_CannotBeMovedOutsideDemoMode()
    {
        var clock = new DemoClock(Mock.Of<IServiceScopeFactory>(), Mock.Of<ILiveSignals>(), Config("true"), Env("Production"));
        Assert.False(clock.Enabled);
        await Assert.ThrowsAsync<InvalidOperationException>(clock.NextDayAsync);
        Assert.Throws<InvalidOperationException>(clock.Reset);
        Assert.Equal(TimeSpan.Zero, DateTimeHelper.DemoShift);
    }

    [Fact]
    public async Task NextDay_MovesTheClock_RunsTheDailyWork_AndSignals()
    {
        var sync = new Mock<IStatusSyncService>();
        var schedule = new Mock<IScheduleService>();
        var reminders = new Mock<IDeadlineReminderService>();
        var signals = new Mock<ILiveSignals>();
        await using var services = new ServiceCollection()
            .AddSingleton(sync.Object).AddSingleton(schedule.Object).AddSingleton(reminders.Object).BuildServiceProvider();
        var clock = new DemoClock(services.GetRequiredService<IServiceScopeFactory>(), signals.Object, Config("true"), Env("Development"));
        var before = DateTimeHelper.Now;

        await clock.NextDayAsync();

        Assert.Equal(1, clock.DaysAhead);
        Assert.InRange(DateTimeHelper.Now - before, TimeSpan.FromDays(1), TimeSpan.FromDays(1) + TimeSpan.FromMinutes(1));
        sync.Verify(s => s.SyncAsync(null, default), Times.Once);
        schedule.Verify(s => s.RunAsync(null, default), Times.Once);
        reminders.Verify(s => s.SendRemindersAsync(null, default), Times.Once);
        signals.Verify(s => s.Send(It.Is<IReadOnlyCollection<string>>(t => t.Single() == LiveTopics.Clock), It.IsAny<IReadOnlyCollection<long>>()), Times.Once);

        clock.Reset();
        Assert.Equal(0, clock.DaysAhead);
    }

    /// <summary>The state each step of the presentation starts from.</summary>
    [Fact]
    public async Task DemoData_IsReadyForEveryStep()
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.ContentRootPath).Returns(_contentRoot);
        var dbName = Guid.NewGuid().ToString();
        await using var services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbName), ServiceLifetime.Singleton)
            .AddSingleton(env.Object)
            .AddSingleton(Microsoft.Extensions.Options.Options.Create(new UploadOptions()))
            .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<IThumbnailService, ThumbnailService>()
            .AddSingleton<IFileStorageService, FileStorageService>()
            .BuildServiceProvider();
        var db = services.GetRequiredService<AppDbContext>();
        await DbSeeder.SeedAccountsAsync(db);
        await DbSeeder.SeedSampleDataAsync(db, services);
        await DbSeeder.SeedGradingAsync(db, services, null);
        await DbSeeder.SeedDemoAsync(db, services);
        await DbSeeder.SeedDemoAsync(db, services); // a second start adds nothing

        var today = DateTimeHelper.Today;
        var all = await db.Competitions.Include(c => c.Milestones).Include(c => c.Submissions).ThenInclude(s => s.Evaluation)
            .Include(c => c.Submissions).ThenInclude(s => s.JudgeEvaluations).ThenInclude(e => e.Judge).ThenInclude(j => j.Account)
            .Include(c => c.Submissions).ThenInclude(s => s.Student).ThenInclude(s => s.Account)
            .Include(c => c.Submissions).ThenInclude(s => s.AwardIssued).ToListAsync();
        Assert.Equal(11, all.Count);
        Assert.Equal(all.Count, all.Select(c => c.Code).Distinct().Count());

        // Grading: only student01's entry is left, and only for teacher01
        var grading = all.Single(c => c.Title == DbSeeder.DemoGradingTitle);
        Assert.Equal(CompetitionStatus.CLOSED, grading.Status);
        var left = Assert.Single(grading.Submissions, s => s.Evaluation == null);
        Assert.Equal("student01", left.Student.Account.Username);
        Assert.Equal("teacher03", Assert.Single(left.JudgeEvaluations).Judge.Account.Username);
        Assert.True(CompetitionSchedule.Of(grading.Milestones).Results > today.AddDays(7)); // "next day" must not publish it

        // Automatic publishing: complete, due in two days
        var publish = all.Single(c => c.Title == DbSeeder.DemoPublishTitle);
        Assert.Equal(CompetitionStatus.CLOSED, publish.Status);
        Assert.All(publish.Submissions, s => Assert.NotNull(s.Evaluation));
        Assert.Equal(today.AddDays(2), CompetitionSchedule.Of(publish.Milestones).Results);

        Assert.Equal(today.AddDays(1), all.Single(c => c.Title == DbSeeder.DemoOpeningTitle).StartDate);

        var published = all.Single(c => c.Title == DbSeeder.DemoPublishedTitle);
        Assert.Equal(CompetitionStatus.GRADED, published.Status);
        Assert.NotNull(published.Submissions.Single(s => s.Student.Account.Username == "student01").AwardIssued);

        // Sale: a running exhibition with student01's painting accepted and not sold
        var fair = await db.Exhibitions.Include(e => e.Entries).ThenInclude(e => e.Submission).ThenInclude(s => s.Student).ThenInclude(s => s.Account)
            .SingleAsync(e => e.Name == DbSeeder.DemoExhibitionName);
        Assert.Equal(ExhibitionStatus.ONGOING, fair.Status);
        Assert.Equal(EntryStatus.ACCEPTED, fair.Entries.Single(e => e.Submission.Student.Account.Username == "student01").Status);

        Assert.Equal(2, await db.Submissions.CountAsync(s => s.ExhibitionOffer != ExhibitionOffer.NONE));
    }
}
