using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;
using InstituteOfFineArts.Web.Infrastructure.Live;
using InstituteOfFineArts.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Infrastructure;

/// <summary>
/// Live updates (Infrastructure/Live): which signals a save gives, that every successful save sends them (and a
/// failed one does not), which pages follow which signals, and the wait until midnight.
/// </summary>
public class LiveUpdatesTests
{
    /// <summary>Keeps what would have been sent.</summary>
    private sealed class FakeSignals : ILiveSignals
    {
        public List<(string[] Topics, long[] Accounts)> Sent { get; } = [];

        public void Send(IReadOnlyCollection<string> topics, IReadOnlyCollection<long> notifiedAccounts)
            => Sent.Add((topics.ToArray(), notifiedAccounts.ToArray()));
    }

    private static (AppDbContext Db, FakeSignals Signals) CreateDb()
    {
        var signals = new FakeSignals();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new LiveChangeInterceptor(signals))
            .Options);
        return (db, signals);
    }

    [Fact]
    public void Topics_ofACompetitionAndItsParts()
    {
        var (topics, _) = LiveTopics.For([new Competition { Id = 12 }, new CompetitionMilestone { CompetitionId = 12 }]);
        Assert.Equal(new HashSet<string> { "competitions", "competition:12" }, topics);
    }

    [Fact]
    public void Topics_ofAGrade_nameTheEntry()
    {
        var (topics, _) = LiveTopics.For([new JudgeEvaluation { SubmissionId = 345 }]);
        Assert.Equal(new HashSet<string> { "submission:345" }, topics);
    }

    [Fact]
    public void Topics_ofAnEntry_nameItsCompetitionToo()
    {
        var (topics, _) = LiveTopics.For([new Submission { Id = 345, CompetitionId = 12 }]);
        Assert.Equal(new HashSet<string> { "submission:345", "competition:12" }, topics);
    }

    [Fact]
    public void Topics_ofExhibitionEntriesAndInvitations()
    {
        var (topics, _) = LiveTopics.For([
            new ExhibitionEntry { Id = 7, ExhibitionId = 3, SubmissionId = 345 },
            new ExhibitionInvitation { Id = 9, ExhibitionId = 3, SubmissionId = 346 },
        ]);
        Assert.Equal(new HashSet<string> { "exhibitions", "exhibition:3", "entry:7", "invitation:9", "submission:345", "submission:346" }, topics);
    }

    [Fact]
    public void Notifications_areSignalledOnlyToTheirAccounts()
    {
        var (topics, accounts) = LiveTopics.For([new Notification { AccountId = 5 }, new Notification { AccountId = 6 }]);
        Assert.Empty(topics);
        Assert.Equal(new HashSet<long> { 5, 6 }, accounts);
    }

    [Fact]
    public void RowsThatNoScreenShows_giveNoSignal()
    {
        var (topics, accounts) = LiveTopics.For([new AuditLog(), new Customer()]);
        Assert.Empty(topics);
        Assert.Empty(accounts);
    }

    [Fact]
    public async Task Save_sendsTheSignals_withTheIdsOfAddedRows()
    {
        var (db, signals) = CreateDb();
        var exhibition = new Exhibition { Name = "Spring", Venue = "Hall A", City = "Hanoi" };
        db.Exhibitions.Add(exhibition);
        db.Notifications.Add(new Notification { AccountId = 5, Title = "t", Message = "m" });

        await db.SaveChangesAsync();

        var (topics, accounts) = Assert.Single(signals.Sent);
        Assert.True(exhibition.Id > 0);
        Assert.Contains($"exhibition:{exhibition.Id}", topics);
        Assert.Contains("exhibitions", topics);
        Assert.Equal([5L], accounts);
    }

    [Fact]
    public async Task Save_ofRowsNoScreenShows_sendsNothing()
    {
        var (db, signals) = CreateDb();
        db.Customers.Add(new Customer { FullName = "Hoang Anh Tuan" });
        await db.SaveChangesAsync();

        Assert.Empty(signals.Sent);
    }

    [Fact]
    public void Save_thatFails_sendsNothing()
    {
        var (db, signals) = CreateDb();
        db.Notifications.Add(new Notification { Id = 1, AccountId = 5, Title = "t", Message = "m" });
        db.SaveChanges();
        signals.Sent.Clear();
        db.ChangeTracker.Clear();

        // Same key again: the save fails
        db.Notifications.Add(new Notification { Id = 1, AccountId = 5, Title = "t", Message = "m" });
        Assert.ThrowsAny<Exception>(() => db.SaveChanges());
        Assert.Empty(signals.Sent);
    }

    [Theory]
    [InlineData("Competitions", "Index", null, "competitions")]
    [InlineData("Competitions", "Details", 12L, "competition:12")]
    [InlineData("Results", "Details", 12L, "competition:12")]
    [InlineData("Submissions", "Details", 345L, "submission:345 competitions")]
    [InlineData("Exhibitions", "Details", 3L, "exhibition:3")]
    [InlineData("ExhibitionEntries", "Details", 7L, "entry:7")]
    [InlineData("Invitations", "Details", 9L, "invitation:9")]
    [InlineData("Dashboard", "Index", null, "competitions exhibitions")]
    [InlineData("Notifications", "Index", null, "notifications")]
    public void Page_followsTheTopicsOfWhatItShows(string controller, string action, long? id, string expected)
        => Assert.Equal(expected, LivePageFilter.TopicsFor(controller, action, id, null, null));

    [Fact]
    public void Page_grading_followsItsEntry()
        => Assert.Equal("submission:345 competitions", LivePageFilter.TopicsFor("Evaluations", "Index", null, 345, null));

    [Theory]
    [InlineData("Competitions", "Create")]
    [InlineData("Submissions", "Edit")]
    [InlineData("Profile", "Index")]
    [InlineData("Reports", "Rpt01")]
    public void Page_formsAndOtherPages_areNotLive(string controller, string action)
        => Assert.Null(LivePageFilter.TopicsFor(controller, action, 1, null, null));

    [Fact]
    public void Clock_waitsUntilJustAfterMidnight()
    {
        Assert.Equal(TimeSpan.FromSeconds(61), LiveClockBackgroundService.UntilNextDay(new DateTime(2026, 12, 19, 23, 59, 0)));
        Assert.Equal(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1), LiveClockBackgroundService.UntilNextDay(new DateTime(2026, 12, 19, 0, 0, 0)));
    }
}
