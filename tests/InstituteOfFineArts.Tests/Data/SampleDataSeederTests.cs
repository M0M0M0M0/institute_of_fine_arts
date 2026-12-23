using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Data.Seed;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.FileStorage;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SkiaSharp;

namespace InstituteOfFineArts.Tests.Data;

/// <summary>
/// Runs the whole sample data seeder (accounts + BE2-01) on an in-memory database and a temporary upload folder,
/// then checks the numbers of docs/plan/04 section 4.2–4.3 and the business rules the data must respect.
/// </summary>
public sealed class SampleDataSeederTests : IAsyncLifetime
{
    /// <summary>Temporary content root (uploads below it), deleted afterwards.</summary>
    private readonly string _contentRoot = Path.Combine(Path.GetTempPath(), "ifa-seed-" + Guid.NewGuid().ToString("N"));

    /// <summary>Service provider shared by the seeder and the checks.</summary>
    private ServiceProvider _services = null!;

    /// <summary>Database filled by the seeder.</summary>
    private AppDbContext Db => _services.GetRequiredService<AppDbContext>();

    /// <summary>Seeds once for all tests of this class instance.</summary>
    public async Task InitializeAsync()
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.ContentRootPath).Returns(_contentRoot);
        var dbName = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbName), ServiceLifetime.Singleton)
            .AddSingleton(env.Object)
            .AddSingleton(Microsoft.Extensions.Options.Options.Create(new UploadOptions()))
            .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<IThumbnailService, ThumbnailService>()
            .AddSingleton<IFileStorageService, FileStorageService>()
            .BuildServiceProvider();

        await DbSeeder.SeedAccountsAsync(Db);
        await DbSeeder.SeedSampleDataAsync(Db, _services);
    }

    /// <summary>Removes the temporary folder.</summary>
    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        if (Directory.Exists(_contentRoot))
        {
            Directory.Delete(_contentRoot, recursive: true);
        }
    }

    /// <summary>7 competitions with the planned statuses; codes CTyyyy-nn are unique.</summary>
    [Fact]
    public async Task Competitions_StatusesAndCodes()
    {
        var all = await Db.Competitions.ToListAsync();
        Assert.Equal(7, all.Count);
        string Status(string title) => all.Single(c => c.Title == title).Status.ToString();
        Assert.Equal("GRADED", Status("Hometown Landscapes"));
        Assert.Equal("GRADED", Status("Wildlife"));
        Assert.Equal("CLOSED", Status("City at Night"));
        Assert.Equal("ONGOING", Status("Colors of Autumn"));
        Assert.Equal("ONGOING", Status("Deadline Today"));
        Assert.Equal("UPCOMING", Status("Lunar New Year 2027"));
        Assert.Equal("UPCOMING", Status("Family Portrait"));
        Assert.All(all, c => Assert.Matches(@"^CT\d{4}-\d{2}$", c.Code));
        Assert.Equal(7, all.Select(c => c.Code).Distinct().Count());
        Assert.All(all, c => Assert.True(Db.CompetitionAwards.Any(a => a.CompetitionId == c.Id)));   // BR-09
        Assert.Equal(6, all.Count(c => c.CoverImagePath != null));
    }

    /// <summary>27 entries (8, 6, 5, 6, 2); one per student per competition; student07 and student10 have none.</summary>
    [Fact]
    public async Task Submissions_CountsAndOwners()
    {
        var subs = await Db.Submissions.Include(s => s.Competition).Include(s => s.Student).ThenInclude(s => s.Account).ToListAsync();
        Assert.Equal(27, subs.Count);
        int Count(string title) => subs.Count(s => s.Competition.Title == title);
        Assert.Equal(new[] { 8, 6, 5, 6, 2, 0, 0 },
            new[] { "Hometown Landscapes", "Wildlife", "City at Night", "Colors of Autumn", "Deadline Today", "Lunar New Year 2027", "Family Portrait" }.Select(Count));
        Assert.Equal(subs.Count, subs.Select(s => (s.CompetitionId, s.StudentId)).Distinct().Count());   // BR-15
        Assert.DoesNotContain(subs, s => s.Student.Account.Username is "student07" or "student10");
        Assert.DoesNotContain(subs, s => s.Competition.Title == "Colors of Autumn" && s.Student.Account.Username == "student01"); // TC-M06-01
        // The whole site is in English, the sample texts too
        Assert.DoesNotContain(subs, s => s.TextContent.Any(c => c == '\u0111' || (c >= '\u1EA0' && c <= '\u1EF9')));
    }

    /// <summary>The sponsor's logo is in two descriptions, survives the sanitizer and its file exists.</summary>
    [Fact]
    public async Task SponsorLogo_InDescriptions()
    {
        var autumn = (await Db.Competitions.SingleAsync(c => c.Title == "Colors of Autumn")).Description;
        var saigon = (await Db.Exhibitions.SingleAsync(e => e.City == "Ho Chi Minh City")).Description;
        var name = Assert.Single(RichText.ContentImages(autumn));
        Assert.Equal(name, Assert.Single(RichText.ContentImages(saigon)));
        Assert.Equal(autumn, RichText.Clean(autumn, allowImages: true));
        var storage = _services.GetRequiredService<IFileStorageService>();
        Assert.True(File.Exists(storage.ResolvePath(storage.ContentImagePath(name))));
    }

    /// <summary>One suspended and one dropped out student (both cannot submit); the others study.</summary>
    [Fact]
    public async Task Students_EnrollmentStatuses()
    {
        var students = await Db.StudentProfiles.Include(s => s.Account).ToDictionaryAsync(s => s.Account.Username, s => s.EnrollmentStatus);
        Assert.Equal(EnrollmentStatus.SUSPENDED, students["student09"]);
        Assert.Equal(EnrollmentStatus.DROPPED, students["student10"]);
        Assert.Equal(8, students.Values.Count(s => s == EnrollmentStatus.STUDYING));
    }

    /// <summary>Every image and thumbnail exists, is a JPEG, and the thumbnail is 400 px wide.</summary>
    [Fact]
    public async Task Submissions_ImagesOnDisk()
    {
        var storage = _services.GetRequiredService<IFileStorageService>();
        foreach (var s in await Db.Submissions.ToListAsync())
        {
            var original = storage.ResolvePath(s.ImagePath);
            Assert.True(File.Exists(original), s.ImagePath);
            Assert.Equal(new FileInfo(original).Length, s.FileSize);
            using var thumb = SKCodec.Create(storage.ResolvePath(s.ThumbnailPath!));
            Assert.Equal(SKEncodedImageFormat.Jpeg, thumb.EncodedFormat);
            Assert.Equal(400, thumb.Info.Width);
        }
    }

    /// <summary>14 evaluations in the two GRADED competitions covering all 6 ratings; the late entry is DISQUALIFIED.</summary>
    [Fact]
    public async Task Evaluations_AllRatings()
    {
        var evaluations = await Db.Evaluations.Include(e => e.Submission).ThenInclude(s => s.Competition).ToListAsync();
        Assert.Equal(14, evaluations.Count);
        Assert.All(evaluations, e => Assert.Equal(CompetitionStatus.GRADED, e.Submission.Competition.Status));
        Assert.Equal(Enum.GetValues<Rating>().Length, evaluations.Select(e => e.Rating).Distinct().Count());
        var late = evaluations.Single(e => e.Submission.SubmittedAt > e.Submission.Competition.EndDate.At(new TimeOnly(23, 59, 59)));
        Assert.Equal(Rating.DISQUALIFIED, late.Rating);                                                    // TC-M07-05
        Assert.NotNull(late.NegativePoints);
        Assert.Equal(3, evaluations.Count(e => e.Rating == Rating.BEST && e.Submission.Competition.Title == "Hometown Landscapes"));
    }

    /// <summary>Before the jury grading: 4 sample awards, within quantity, of their own competition (the ranking replaces them afterwards, BR-30).</summary>
    [Fact]
    public async Task Awards_BeforeGrading()
    {
        var issued = await Db.AwardsIssued.Include(a => a.Submission).ThenInclude(s => s.Evaluation)
            .Include(a => a.CompetitionAward).ThenInclude(a => a.Competition).ToListAsync();
        Assert.Equal(4, issued.Count);
        Assert.All(issued, a => Assert.Equal(Rating.BEST, a.Submission.Evaluation!.Rating));
        Assert.All(issued, a => Assert.Equal(a.CompetitionAward.CompetitionId, a.Submission.CompetitionId));
        Assert.All(issued.GroupBy(a => a.CompetitionAwardId), g => Assert.True(g.Count() <= g.First().CompetitionAward.Quantity)); // quantity
        Assert.DoesNotContain(issued, a => a.CompetitionAward.AwardName == "Third Prize" && a.CompetitionAward.Competition.Title == "Hometown Landscapes");
    }

    /// <summary>3 exhibitions (one cancelled, its 2 entries withdrawn) / 10 entries; only BEST/BETTER of GRADED competitions; 3 sold, 1 of them not paid; 3 customers.</summary>
    [Fact]
    public async Task Exhibitions_EntriesAndSales()
    {
        var entries = await Db.ExhibitionEntries.Include(e => e.Exhibition)
            .Include(e => e.Submission).ThenInclude(s => s.Evaluation)
            .Include(e => e.Submission).ThenInclude(s => s.Competition).ToListAsync();
        Assert.Equal(3, await Db.Customers.CountAsync());
        Assert.Equal(3, await Db.Exhibitions.CountAsync());
        Assert.Equal(10, entries.Count);
        Assert.All(entries, e => Assert.Equal(e.Exhibition.Status == ExhibitionStatus.CANCELLED, e.Status == EntryStatus.WITHDRAWN));
        Assert.All(entries.Where(e => e.Status == EntryStatus.WITHDRAWN), e => Assert.Contains("cancelled", e.RejectReason));
        Assert.All(entries, e => Assert.Contains(e.Submission.Evaluation!.Rating, new[] { Rating.BEST, Rating.BETTER })); // BR-40
        Assert.All(entries, e => Assert.Equal(CompetitionStatus.GRADED, e.Submission.Competition.Status));

        var sold = entries.Where(e => e.Status == EntryStatus.SOLD).ToList();
        Assert.Equal(3, sold.Count);
        Assert.All(sold, e => Assert.True(e.SoldPrice > 0 && e.SoldDate != null && e.CustomerId != null));   // BR-44
        Assert.Single(sold, e => !e.PaidToStudent);                                                      // TC-M09-07
        Assert.All(sold.Where(e => e.PaidToStudent), e => Assert.Equal(e.SoldPrice, e.PaidAmount));      // BR-45
        Assert.Equal(new[] { ExhibitionStatus.FINISHED, ExhibitionStatus.CANCELLED, ExhibitionStatus.UPCOMING },
            (await Db.Exhibitions.OrderBy(x => x.StartDate).ToListAsync()).Select(x => x.Status));

        // One open invitation (BR-51), for a painting that can still be shown there
        var invitation = Assert.Single(await Db.ExhibitionInvitations.Include(i => i.Exhibition).ToListAsync());
        Assert.Equal(InvitationStatus.PENDING, invitation.Status);
        Assert.True(invitation.RespondBy < invitation.Exhibition.StartDate);
        Assert.DoesNotContain(entries, e => e.SubmissionId == invitation.SubmissionId
            && (e.Status is EntryStatus.SOLD or EntryStatus.ACCEPTED || e.ExhibitionId == invitation.ExhibitionId));

        // The sample keeps at most one PENDING/ACCEPTED entry per painting (BR-43 allows more at different times)
        Assert.All(entries.Where(e => e.Status is EntryStatus.PENDING or EntryStatus.ACCEPTED).GroupBy(e => e.SubmissionId), g => Assert.Single(g));
    }
}
