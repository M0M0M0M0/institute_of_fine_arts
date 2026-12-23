using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Theme = InstituteOfFineArts.Web.Data.Seed.SampleArtwork.Theme;

namespace InstituteOfFineArts.Web.Data.Seed;

/// <summary>
/// Sample data for a presentation, added in demo mode only (Infrastructure/Demo). Every step of the presentation has its
/// own rows, so showing one does not use up the data of another; all dates are relative to the day of the seed:
/// <list type="bullet">
/// <item><b>Fruit and Flowers</b>: closed, 4 of 5 entries graded by both judges; teacher01 still has to grade student01's
/// entry. Grade it, then publish.</item>
/// <item><b>Faces and Characters</b>: closed, every entry graded, results published automatically two days later.</item>
/// <item><b>Sketchbook Challenge</b>: open since the day of the seed, no entries yet.</item>
/// <item><b>Stories of the Sea</b>: published; its paintings hang in <b>Winter Art Fair (Hanoi)</b>, an exhibition that is
/// running now, accepted and not sold yet.</item>
/// <item>Two paintings of the Wildlife competition are offered to exhibitions, so the pool is not empty.</item>
/// </list>
/// </summary>
public static partial class DbSeeder
{
    /// <summary>One demo entry: student number, score each judge is close to, picture of the archive and texts.</summary>
    private sealed record DemoEntry(int Student, decimal Score, string Picture, string Title, TextType TextType, string Text, string Description);

    /// <summary>Title of the competition whose last entry is graded during the presentation.</summary>
    internal const string DemoGradingTitle = "Fruit and Flowers";

    /// <summary>Title of the competition published by the schedule job during the presentation.</summary>
    internal const string DemoPublishTitle = "Faces and Characters";

    /// <summary>Title of the competition that is open and has no entries yet.</summary>
    internal const string DemoOpeningTitle = "Sketchbook Challenge";

    /// <summary>Title of the published competition whose paintings hang in the running exhibition.</summary>
    internal const string DemoPublishedTitle = "Stories of the Sea";

    /// <summary>Name of the running exhibition.</summary>
    internal const string DemoExhibitionName = "Winter Art Fair (Hanoi)";

    /// <summary>Inserts the presentation data once, after the accounts, the sample data and the criteria library.</summary>
    /// <param name="db">DbContext used to insert the data</param>
    /// <param name="services">Scoped services (file storage and thumbnails for the pictures)</param>
    internal static async Task SeedDemoAsync(AppDbContext db, IServiceProvider services)
    {
        if (await db.Competitions.AnyAsync(c => c.Title == DemoGradingTitle))
        {
            return;
        }
        var today = DateTimeHelper.Today;
        var staff = await db.StaffProfiles.Include(s => s.Account).ToDictionaryAsync(s => s.Account.Username, s => s.Id);
        var staff01 = staff["staff01"];
        var staff02 = staff["staff02"];
        long[] jury = [staff["teacher01"], staff["teacher03"]];

        // ---- published, its paintings go to the running exhibition
        var sea = await AddDemoCompetitionAsync(db, services, jury, resultsIn: -10, cover: "6a166f0d-3095-4470-8d99-2cf160c9413b",
            NewCompetition(DemoPublishedTitle, -50, -20, staff02, "Boats, harbours, beaches: show us what the sea means to you.",
                "One original painting per student. A short poem, quotation or story must accompany the painting.",
                ("First Prize", 1, 300m, 1, "Certificate and art supplies voucher"), ("Second Prize", 2, 200m, 1, "Certificate")),
            new(1, 94m, "b6e9cf0e-fa83-4507-8f96-4199e3d85af5", "Golden Harbour", TextType.POEM,
                "The ships come home with folded wings,\nand all the golden water sings.", "Oil painting of a harbour at sunset."),
            new(2, 88m, "7a87f86c-c6c7-42e0-a433-28f944de30f1", "House on the Cliff", TextType.STORY,
                "My uncle's house stood so close to the sea that we could hear it breathe.", "Oil painting with short, bright brushstrokes."),
            new(3, 83m, "b7ab66f0-1522-46e6-b6e0-128875563fbb", "Pink Rocks", TextType.OTHER,
                "In the morning the rocks are pink for ten minutes.", "Oil study of the rocks at low tide."),
            new(4, 76m, "25fd02c7-2296-4e89-853e-20f22740b8ce", "White Sails", TextType.QUOTATION,
                "\"The sea is everything.\" – Jules Verne", "A sailing ship leaving the bay."),
            new(5, 71m, "02c8ff0d-dc16-4120-b611-90a2ed8de407", "Waiting on the Beach", TextType.STORY,
                "They waited for the boats every evening, whatever the weather.", "Oil painting of women on the beach."));
        await PublishDemoAsync(db, sea.Competition, staff02, -10);

        // ---- the last grade is given during the presentation: teacher01 has not graded student01's entry yet
        var fruit = await AddDemoCompetitionAsync(db, services, jury, resultsIn: 30, cover: "1cdc0a46-e3c1-4d58-8655-4982be66989a",
            NewCompetition(DemoGradingTitle, -21, -1, staff01, "Still life: fruit, flowers and the light that falls on them.",
                "One original painting per student. A short poem, quotation or story must accompany the painting.",
                ("First Prize", 1, 300m, 1, "Certificate and art supplies voucher"), ("Second Prize", 2, 200m, 1, "Certificate"),
                ("Third Prize", 3, 100m, 1, "Certificate")),
            new(1, 94m, "d98e041f-d7b8-4dd0-9b62-35965df834af", "Peaches on a Stone Table", TextType.POEM,
                "A handful of summer on cold grey stone,\nthe last light keeps it for its own.", "Oil painting of peaches and grapes."),
            new(2, 86m, "c27d6345-f24b-472b-a1ce-f58631245732", "The Fruit Basket", TextType.OTHER,
                "The bird was not invited.", "Oil painting of a basket of fruit and a parrot."),
            new(3, 74m, "cd92db59-8548-46ab-8010-a47b4eb61576", "White Lotus", TextType.POEM,
                "What in the pond is fairer than the lotus there,\ngreen leaves, white petals, gold within its care.", "Watercolor of two white lotus flowers."),
            new(4, 58m, "ef47dd2d-80d6-45ad-a21d-3c9dd06c570e", "Flowers in a Red Vase", TextType.OTHER,
                "I used only three colours.", "Gouache in the style of folk art."),
            new(5, 81m, "406ecbcb-7d90-4114-92bd-f2351e05460f", "Garden Visitor", TextType.STORY,
                "The little bird came to the same flowers every day for a week.", "Watercolor and ink."));
        var toGrade = fruit.Entries[0].Id;
        db.JudgeEvaluations.Remove(await db.JudgeEvaluations.Include(e => e.Scores).SingleAsync(e => e.SubmissionId == toGrade && e.JudgeId == jury[0]));
        await db.SaveChangesAsync();
        await JuryResults.RecomputeAsync(db, fruit.Competition.Id);

        // ---- every entry graded: the schedule job publishes it two days later
        var faces = await AddDemoCompetitionAsync(db, services, jury, resultsIn: 2, cover: "160418dd-3a76-4a49-9240-f9570931f7e5",
            NewCompetition(DemoPublishTitle, -42, -12, staff02, "A face can tell a whole story. Paint someone you know or someone you imagine.",
                "One original painting per student. A short poem, quotation or story must accompany the painting.",
                ("First Prize", 1, 250m, 1, "Certificate and voucher"), ("Second Prize", 2, 150m, 1, "Certificate")),
            new(2, 93m, "71bb0716-e565-40d2-9960-01437a6ccb1d", "The Green Hat", TextType.STORY,
                "My sister only agreed to pose because of the hat.", "Oil portrait."),
            new(1, 87m, "8a702273-a8b3-4883-a697-1e3d6f5455c9", "Looking Down", TextType.POEM,
                "She reads a letter no one sees,\nthe blue behind her is the breeze.", "Watercolor portrait, painted in one sitting."),
            new(4, 79m, "74df6f92-b371-42c7-b835-b4cb9ae167b6", "Quiet Profile", TextType.OTHER,
                "A study of one line.", "Tempera on board."),
            new(6, 68m, "4a30a65e-8568-49d4-8fbb-cb6ff033d27e", "After School", TextType.STORY,
                "He said he would rest for five minutes.", "Oil painting of my little brother."));
        _ = faces;

        // ---- open since today, no entries yet
        await AddDemoCompetitionAsync(db, services, jury, resultsIn: 50, cover: "87a42764-a9db-4dea-974b-32e762211222",
            NewCompetition(DemoOpeningTitle, 0, 21, staff01, "Quick studies of the places you pass every day.",
                "One entry per student, up to 5 pages of your sketchbook.",
                ("First Prize", 1, 150m, 1, "Certificate and sketchbook set")));

        // ---- exhibition running now: paintings to sell
        var fair = new Exhibition
        {
            Name = DemoExhibitionName, Venue = "IFA North Gallery, 1 Sample Street", City = "Hanoi", Organizer = "Institute of Fine Arts",
            Description = $"Paintings of the {DemoPublishedTitle} competition, for sale until the last day.",
            StartDate = today.AddDays(-3), EndDate = today.AddDays(10), CreatedBy = staff02,
        };
        fair.Status = CompetitionStatusResolver.Resolve(fair, today);
        db.Exhibitions.Add(fair);
        await db.SaveChangesAsync();
        var customer = await db.Customers.OrderBy(c => c.Id).FirstAsync();
        db.ExhibitionEntries.AddRange(
            Entry(fair, sea.Entries[0], 280m, EntryStatus.ACCEPTED, staff02),
            Entry(fair, sea.Entries[1], 220m, EntryStatus.ACCEPTED, staff02),
            Entry(fair, sea.Entries[2], 180m, EntryStatus.ACCEPTED, staff02),
            Sold(fair, sea.Entries[3], 150m, 160m, today.AddDays(-1), customer, paidOn: null, staff02));

        // ---- exhibition pool (BR-55)
        foreach (var (title, offer, price) in new[] { ("Owl at Midnight", ExhibitionOffer.SALE, (decimal?)160m), ("Butterflies", ExhibitionOffer.DISPLAY, null) })
        {
            var painting = await db.Submissions.FirstOrDefaultAsync(s => s.Title == title && s.Competition.Title == "Wildlife");
            if (painting != null)
            {
                painting.ExhibitionOffer = offer;
                painting.OfferPrice = price;
            }
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Saves a demo competition with its cover, jury, criteria and timeline, then its entries, every judge's grades and
    /// the results calculated from them. The entries are returned in the given order.
    /// </summary>
    private static async Task<(Competition Competition, List<Submission> Entries)> AddDemoCompetitionAsync(AppDbContext db, IServiceProvider services,
        long[] jury, int resultsIn, string cover, Competition competition, params DemoEntry[] entries)
    {
        var files = services.GetRequiredService<IFileStorageService>();
        var thumbnails = services.GetRequiredService<IThumbnailService>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var pictures = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "database", "seed-images", "nga", "images"));
        byte[] Picture(string name, int number, int width, int height)
            => LoadSeedImage(pictures, name + ".jpg") ?? SampleArtwork.Create(Theme.Landscape, 2000 + number, width, height);

        var codes = await db.Competitions.Select(c => c.Code).ToListAsync();
        competition.Code = NextArchiveCode(codes, competition.StartDate.Year);
        db.Competitions.Add(competition);
        await db.SaveChangesAsync();
        competition.CoverImagePath = await WriteImageAsync(files, $"competitions/{competition.Id}/cover-{Guid.NewGuid()}.jpg",
            Picture(cover, (int)competition.Id, 1600, 600));

        // Jury, weighted criteria and timeline (BR-29)
        for (var i = 0; i < jury.Length; i++)
        {
            db.CompetitionJudges.Add(new CompetitionJudge { CompetitionId = competition.Id, JudgeId = jury[i], IsChair = i == 0 });
        }
        var criteria = await db.GradingCriteria.ToDictionaryAsync(c => c.Name, c => c.Id);
        var rows = CriteriaSets[0].Select((c, i) => new CompetitionCriterion
        {
            CompetitionId = competition.Id, CriterionId = criteria[c.Name], WeightPercent = c.Weight, SortOrder = i,
        }).ToList();
        db.CompetitionCriteria.AddRange(rows);
        var results = DateTimeHelper.Today.AddDays(resultsIn);
        foreach (var (type, date) in new[]
                 {
                     (MilestoneType.ANNOUNCED, DateOnly.FromDateTime(competition.StartDate).AddDays(-14)),
                     (MilestoneType.GRADING_START, DateOnly.FromDateTime(competition.EndDate).AddDays(1)),
                     (MilestoneType.GRADING_END, results.AddDays(-1)),
                     (MilestoneType.RESULTS, results),
                 })
        {
            db.CompetitionMilestones.Add(new CompetitionMilestone
            {
                CompetitionId = competition.Id, Type = type, Date = type == MilestoneType.GRADING_END ? CompetitionTime.Until(date, null) : CompetitionTime.From(date, null), Title = CompetitionSchedule.Label(type),
            });
        }
        await db.SaveChangesAsync();

        // Entries with their picture
        var submissions = new List<Submission>();
        foreach (var e in entries)
        {
            var username = $"student{e.Student:D2}";
            var student = await db.StudentProfiles.Include(s => s.Account).SingleAsync(s => s.Account.Username == username);
            var bytes = Picture(e.Picture, submissions.Count, 1200, 900);
            var guid = Guid.NewGuid();
            var imagePath = await WriteImageAsync(files, $"submissions/{competition.Id}/{guid}.jpg", bytes);
            var thumbPath = $"thumbnails/{competition.Id}/{guid}.jpg";
            await thumbnails.CreateAsync(files.ResolvePath(imagePath), files.ResolvePath(thumbPath), 400);
            submissions.Add(new Submission
            {
                CompetitionId = competition.Id, StudentId = student.Id, Student = student, Title = e.Title, ImagePath = imagePath, ThumbnailPath = thumbPath,
                OriginalFileName = Slug(e.Title) + ".jpg", FileSize = bytes.Length, TextType = e.TextType, TextContent = e.Text, Description = e.Description,
                SubmittedAt = competition.StartDate.AddDays(3 + 3 * submissions.Count).AddHours(9 + submissions.Count).AddMinutes(20),
            });
        }
        db.Submissions.AddRange(submissions);
        await db.SaveChangesAsync();
        await AddMissingPicturesAsync(db);

        // Grades of every judge, one point above and below the planned score, then the results
        for (var i = 0; i < submissions.Count; i++)
        {
            for (var j = 0; j < jury.Length; j++)
            {
                var rating = GradingMath.RatingOf(entries[i].Score, GradingMath.DefaultThresholds);
                db.JudgeEvaluations.Add(NewJudgeEvaluation(submissions[i], jury[j], rows, entries[i].Score + (j == 0 ? 1m : -1m), i + j, rating,
                    DateOnly.FromDateTime(competition.EndDate).AddDays(1)));
            }
        }
        await db.SaveChangesAsync();
        if (submissions.Count > 0)
        {
            await JuryResults.RecomputeAsync(db, competition.Id);
        }
        return (competition, submissions);
    }

    /// <summary>Publishes a graded demo competition: the awards come from the ranking (BR-30, BR-31).</summary>
    private static async Task PublishDemoAsync(AppDbContext db, Competition competition, long staffId, int dayOffset)
    {
        Publish(competition, staffId, dayOffset, "Congratulations to the winners and to everyone who took part.");
        var ranked = await db.Evaluations.Where(e => e.Submission.CompetitionId == competition.Id && e.TotalScore != null)
            .Select(e => new GradingMath.Ranked(e.SubmissionId, e.TotalScore!.Value)).ToListAsync();
        foreach (var w in GradingMath.Awards(ranked, competition.Awards.Select(a => new GradingMath.AwardSlot(a.Id, a.Rank, a.Quantity)).ToList()))
        {
            db.AwardsIssued.Add(new AwardIssued
            {
                CompetitionAwardId = w.AwardId, SubmissionId = w.SubmissionId, IssuedBy = staffId,
                IssuedDate = DateTimeHelper.Today.AddDays(dayOffset), Remarks = $"Place {w.Place} in the jury ranking.",
            });
        }
        await db.SaveChangesAsync();
    }
}
