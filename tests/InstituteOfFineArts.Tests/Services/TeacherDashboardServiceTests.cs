using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>TC-M11-02: the teacher's dashboard counts only the competitions they judge and the entries they graded themselves.</summary>
public class TeacherDashboardServiceTests : IDisposable
{
    private const long Me = 1, Other = 2;

    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0);

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private TeacherDashboardService Service => new(_db);

    public void Dispose() => _db.Dispose();

    /// <summary>A competition closing so many days from now, with entries: true = graded by me, false = graded by the other judge only.</summary>
    private async Task<Competition> AddAsync(string title, int closesIn, long[] judges, params bool[] gradedByMe)
    {
        var competition = new Competition
        {
            Code = title, Title = title, StartDate = Now.AddDays(closesIn - 10), EndDate = Now.AddDays(closesIn),
            Judges = judges.Select(j => new CompetitionJudge { JudgeId = j }).ToList(),
            Submissions = gradedByMe.Select((mine, i) => new Submission
            {
                StudentId = i + 1, Title = "Painting", ImagePath = "x.jpg", OriginalFileName = "x.jpg",
                JudgeEvaluations = [new JudgeEvaluation { JudgeId = mine ? Me : Other }],
            }).ToList(),
        };
        _db.Competitions.Add(competition);
        await _db.SaveChangesAsync();
        return competition;
    }

    /// <summary>Closed competitions: most entries left first; the other judge's grades do not count as mine.</summary>
    [Fact]
    public async Task ToGrade_MostLeftFirst()
    {
        await AddAsync("One left", -2, [Me, Other], true, false);
        await AddAsync("Two left", -1, [Me], false, false);
        await AddAsync("Not my jury", -1, [Other], false);
        var published = await AddAsync("Published", -5, [Me], false);
        published.Status = CompetitionStatus.GRADED;
        await _db.SaveChangesAsync();

        var page = await Service.GetAsync(Me, Now);

        Assert.Equal([("Two left", 2, 0, 2), ("One left", 2, 1, 1)], page.ToGrade.Select(c => (c.Title, c.Total, c.Evaluated, c.Left)));
    }

    /// <summary>The grading days come from the timeline of the competition.</summary>
    [Fact]
    public async Task ToGrade_GradingDays()
    {
        var competition = await AddAsync("Autumn", -1, [Me], false);
        competition.Milestones =
        [
            new CompetitionMilestone { Type = MilestoneType.GRADING_START, Title = "Grading starts", Date = Now.AddDays(1) },
            new CompetitionMilestone { Type = MilestoneType.GRADING_END, Title = "Grading ends", Date = Now.AddDays(5) },
        ];
        await _db.SaveChangesAsync();

        var row = Assert.Single((await Service.GetAsync(Me, Now)).ToGrade);

        Assert.Equal((Now.AddDays(1), Now.AddDays(5)), (row.GradingStart, row.GradingEnd));
    }

    /// <summary>Closing soon: my ongoing competitions, the nearest deadline first, at most five; not the upcoming ones.</summary>
    [Fact]
    public async Task ClosingSoon_NearestFirst()
    {
        for (var day = 7; day >= 1; day--) await AddAsync("Day " + day, day, [Me]);
        await AddAsync("Not my jury", 1, [Other]);
        await AddAsync("Upcoming", 30, [Me]);

        var page = await Service.GetAsync(Me, Now);

        Assert.Equal(["Day 1", "Day 2", "Day 3", "Day 4", "Day 5"], page.ClosingSoon.Select(c => c.Title));
        Assert.Empty(page.ToGrade);
    }
}
