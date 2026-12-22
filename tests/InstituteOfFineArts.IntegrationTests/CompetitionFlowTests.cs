using System.Globalization;
using System.Net;
using InstituteOfFineArts.Tests;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>The main work of the institute through the real pages, as each role does it.</summary>
[Collection(SiteCollection.Name)]
public sealed class CompetitionFlowTests(Site site)
{
    private static string Day(int fromToday) => DateTimeHelper.Today.AddDays(fromToday).ToString("yyyy-MM-dd");

    private static string Money(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// TC-M05-01, TC-M06-01, TC-M07-02, TC-M07-03, TC-M08-01, TC-M08-02, TC-M08-07, TC-M02-03, TC-M02-04: a competition from the first form to the prizes:
    /// staff create it, two students enter, the jury grades, staff publish, the winner sees award and score sheet, guests see the painting.
    /// </summary>
    [Fact]
    public async Task FromCompetitionToAward()
    {
        var (id, entries) = await PublishedCompetitionAsync("Spring Garden Flow");

        var winner = await site.As("student05");
        (await winner.Open($"/student/submissions/{entries[0]}")).Shows("87.50 / 100", "Results published");
        (await winner.Open("/notifications")).Shows("Spring Garden Flow");
        (await winner.Open("/student/awards")).Shows("Spring Garden Flow", "First Prize");
        (await (await site.As("staff01")).Open("/staff/awards")).Shows("Spring Garden Flow");
        using var guest = site.Guest();
        (await guest.Open($"/gallery/artworks/{entries[0]}")).Shows("Painting 1 of Spring Garden Flow", "First Prize");
        (await guest.Open($"/gallery/competitions/{id}")).Shows("First Prize");
        Assert.Equal(CompetitionStatus.GRADED, await site.Db(db => db.Competitions.Where(c => c.Id == id).Select(c => c.Status).SingleAsync()));

        // TC-M08-05: awards are never given by hand · TC-M07-10: nobody grades a published competition
        var teacher = await site.As("teacher01");
        Assert.DoesNotContain("name=\"Form.Scores[0].Score\"", (await teacher.Try($"/teacher/evaluations/{entries[0]}")).Html);
    }

    /// <summary>
    /// TC-M09-01, TC-M09-02, TC-M09-05, TC-M09-07, TC-M09-08: exhibition → proposal → accepted → sold → paid; guests see the
    /// asking price, then the sale price, and never the buyer (BR-56).
    /// </summary>
    [Fact]
    public async Task FromExhibitionToPayment()
    {
        var (_, entries) = await PublishedCompetitionAsync("Exhibition Flow");
        var staff = await site.As("staff01");
        var student = await site.As("student05");
        using var guest = site.Guest();

        var page = await staff.Send(await staff.Open("/staff/exhibitions/new"), "form.form-sheet", new()
        {
            ["Name"] = "Flow Exhibition", ["Venue"] = "Lotus Hall", ["City"] = "Hanoi", ["StartDate"] = Day(3), ["EndDate"] = Day(9),
        });
        page.Shows("Exhibition created.");
        var exhibition = page.Id;
        (await guest.Open("/exhibitions?Keyword=Lotus")).Shows("Flow Exhibition");

        // The student proposes; staff cannot record a payment or a sale yet, then accept
        page = await student.Send(await student.Open($"/student/exhibition-entries/new?exhibitionId={exhibition}"), "form.form-sheet",
            new() { ["SubmissionId"] = entries[0].ToString(), ["AskingPrice"] = "200" });
        page.Shows("has been proposed");
        var entry = await site.Db(db => db.ExhibitionEntries.Where(e => e.ExhibitionId == exhibition).Select(e => e.Id).SingleAsync());
        Assert.DoesNotContain("For sale", (await guest.Open($"/gallery/artworks/{entries[0]}")).Text);
        page = await staff.Send(await staff.Open($"/staff/exhibition-entries/{entry}"), "form[action$='/accept']");
        page.Shows("Accepted");
        (await guest.Open($"/gallery/artworks/{entries[0]}")).Shows("For sale", "$200.00", "Flow Exhibition");
        (await guest.Open("/gallery/all?Sale=ForSale")).Shows("Painting 1 of Exhibition Flow");

        // The exhibition opens; a customer buys the painting
        await site.Db(async db =>
        {
            var e = await db.Exhibitions.SingleAsync(x => x.Id == exhibition);
            e.StartDate = DateTimeHelper.Today.AddDays(-1);
            return await db.SaveChangesAsync();
        });
        page = await staff.Send(await staff.Open("/staff/customers/new"), "form.form-sheet", new() { ["FullName"] = "Private Buyer", ["Phone"] = "0901234567" });
        page.Shows("Customer created.");
        var customer = await site.Db(db => db.Customers.Where(c => c.FullName == "Private Buyer").Select(c => c.Id).SingleAsync());
        page = await staff.Send(await staff.Open($"/staff/exhibition-entries/{entry}"), "form[action$='/sold']",
            new() { ["SoldForm.SoldPrice"] = "", ["SoldForm.SoldDate"] = Day(0), ["SoldForm.CustomerId"] = customer.ToString() });
        Assert.Equal(EntryStatus.ACCEPTED, await StatusOf(entry));                        // TC-M09-06: the price is required
        page = await staff.Send(await staff.Open($"/staff/exhibition-entries/{entry}"), "form[action$='/sold']",
            new() { ["SoldForm.SoldPrice"] = "250", ["SoldForm.SoldDate"] = Day(0), ["SoldForm.CustomerId"] = customer.ToString() });
        page.Shows("Sold", "$250.00", "Private Buyer");
        var publicPage = (await guest.Open($"/gallery/artworks/{entries[0]}")).Shows("Sold", "$250.00");
        Assert.DoesNotContain("Private Buyer", publicPage.Html);
        Assert.DoesNotContain("Private Buyer", (await guest.Open($"/exhibitions/{exhibition}")).Html);

        // The student gets the whole price; nothing less is accepted
        page = await staff.Send(await staff.Open($"/staff/exhibition-entries/{entry}"), "form[action$='/paid']", new() { ["PaidForm.PaidAmount"] = "100", ["PaidForm.PaidDate"] = Day(0) });
        page.Shows("full sale price");
        page = await staff.Send(await staff.Open($"/staff/exhibition-entries/{entry}"), "form[action$='/paid']", new() { ["PaidForm.PaidAmount"] = "250", ["PaidForm.PaidDate"] = Day(0) });
        Assert.True(await site.Db(db => db.ExhibitionEntries.Where(e => e.Id == entry).Select(e => e.PaidToStudent).SingleAsync()), page.Text);
        (await student.Open($"/student/exhibition-entries/{entry}")).Shows("$250.00", "Paid");

        // TC-M09-09: a paid sale stays as it is
        page = await (await site.As("admin01")).Try("/admin/sales");
        Assert.DoesNotContain($"/admin/sales/{entry}/void", page.Html);
    }

    /// <summary>TC-M09-12, TC-M09-13: staff invite a student; the painting enters the exhibition with the student's price.</summary>
    [Fact]
    public async Task Invitation_Accepted()
    {
        var (_, entries) = await PublishedCompetitionAsync("Invitation Flow");
        var staff = await site.As("staff02");
        var exhibition = await NewExhibitionAsync("Invitation Exhibition");

        var form = await staff.Open($"/staff/exhibitions/{exhibition}/invitations/new?Painting=Invitation+Flow");
        (await staff.Send(form, "form[method=post][novalidate]", new() { ["RespondBy"] = Day(5) })).Shows("choose");
        (await staff.Send(form, "form[method=post][novalidate]", new() { ["SubmissionIds"] = entries[0].ToString(), ["RespondBy"] = Day(5) })).Shows("1 invitation sent");

        var student = await site.As("student05");
        var invitation = await site.Db(db => db.ExhibitionInvitations.Where(i => i.ExhibitionId == exhibition).Select(i => i.Id).SingleAsync());
        var page = await student.Open($"/student/invitations/{invitation}");
        (await student.Send(page, "form[action$='/accept']", new() { ["AskingPrice"] = "" })).Shows("price");
        (await student.Send(page, "form[action$='/accept']", new() { ["AskingPrice"] = "220" })).Shows("now in the exhibition");
        Assert.Equal(220m, await site.Db(db => db.ExhibitionEntries.Where(e => e.ExhibitionId == exhibition && e.Status == EntryStatus.ACCEPTED).Select(e => e.AskingPrice).SingleAsync()));
    }

    /// <summary>BR-55: a painting offered to the pool is added by the staff; cancelling the exhibition withdraws it (TC-M09-10).</summary>
    [Fact]
    public async Task Pool_AddedThenExhibitionCancelled()
    {
        var (_, entries) = await PublishedCompetitionAsync("Pool Flow");
        var student = await site.As("student05");
        var staff = await site.As("staff01");
        var exhibition = await NewExhibitionAsync("Pool Exhibition");

        var offers = await student.Open("/student/exhibition-offers");
        (await student.Send(offers, $"form[action^='/student/exhibition-offers/{entries[0]}']", new() { ["Offer"] = "SALE", ["OfferPrice"] = "180" })).Shows("choice has been saved");
        var pool = await staff.Open($"/staff/exhibitions/{exhibition}/pool?Painting=Pool+Flow");
        (await staff.Send(pool, "form[method=post][novalidate]", new() { ["SubmissionIds"] = entries[0].ToString() })).Shows("1 painting added");

        var details = await staff.Open($"/staff/exhibitions/{exhibition}");
        await staff.Send(details, "form[action$='/cancel']", new() { ["reason"] = "" });
        Assert.Null(await site.Db(db => db.Exhibitions.Where(e => e.Id == exhibition).Select(e => e.CancelledAt).SingleAsync()));
        (await staff.Send(details, "form[action$='/cancel']", new() { ["reason"] = "The hall is closed" })).Shows("cancelled");
        Assert.Equal(EntryStatus.WITHDRAWN, await site.Db(db => db.ExhibitionEntries.Where(e => e.ExhibitionId == exhibition).Select(e => e.Status).SingleAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await site.Guest().Try($"/exhibitions/{exhibition}")).Status);
    }

    /// <summary>TC-M08-09, TC-M08-10: staff disqualify after publishing (reason required); the administrator reopens the results.</summary>
    [Fact]
    public async Task Corrections_AfterPublishing()
    {
        var (id, entries) = await PublishedCompetitionAsync("Correction Flow");
        var staff = await site.As("staff01");
        var admin = await site.As("admin01");
        using var guest = site.Guest();

        await staff.Send(await staff.Open($"/staff/submissions/{entries[0]}"), "form[action$='/disqualify']", new() { ["Reason"] = "" });
        await guest.Open($"/gallery/artworks/{entries[0]}");
        (await staff.Send(await staff.Open($"/staff/submissions/{entries[0]}"), "form[action$='/disqualify']", new() { ["Reason"] = "Copied work" })).Shows("disqualified", "Copied work");
        Assert.Equal(HttpStatusCode.NotFound, (await guest.Try($"/gallery/artworks/{entries[0]}")).Status);
        Assert.False(await site.Db(db => db.AwardsIssued.AnyAsync(a => a.SubmissionId == entries[0])));

        var results = await admin.Open($"/admin/results/{id}");
        (await admin.Send(results, "form[action$='/reopen']", new() { ["Reason"] = "A score was wrong" })).Shows("reopened");
        Assert.NotEqual(CompetitionStatus.GRADED, await site.Db(db => db.Competitions.Where(c => c.Id == id).Select(c => c.Status).SingleAsync()));
        Assert.Equal(HttpStatusCode.NotFound, (await guest.Try($"/gallery/artworks/{entries[1]}")).Status);
    }

    /// <summary>TC-M05-02, TC-M05-09, TC-M05-13: a wrong competition form comes back with the messages and the typed values, and nothing is saved.</summary>
    [Fact]
    public async Task CompetitionForm_Mistakes()
    {
        var staff = await site.As("staff01");
        var values = await CompetitionValuesAsync(staff, "Wrong Competition");
        var before = await site.Db(db => db.Competitions.CountAsync());

        values["EndDate"] = Day(1);
        values["Criteria[1].Weight"] = "30";
        var page = await staff.Send(await staff.Open("/staff/competitions/new"), "form.form-sheet", values);
        page.Shows("must close after they open");
        Assert.Contains("Wrong Competition", page.Html);
        values["EndDate"] = Day(10);
        (await staff.Send(await staff.Open("/staff/competitions/new"), "form.form-sheet", values)).Shows("100");
        values["Title"] = "";
        (await staff.Send(await staff.Open("/staff/competitions/new"), "form.form-sheet", values)).Shows("title");

        Assert.Equal(before, await site.Db(db => db.Competitions.CountAsync()));
    }

    /// <summary>TC-M05-04, TC-M05-05, TC-M05-06, TC-M11-04: edit with history, delete without entries, never with entries.</summary>
    [Fact]
    public async Task Competition_EditHistoryDelete()
    {
        var staff = await site.As("staff01");
        var created = await staff.Send(await staff.Open("/staff/competitions/new"), "form.form-sheet", await CompetitionValuesAsync(staff, "Edit Me"));
        var id = created.Id;

        (await staff.Send(await staff.Open($"/staff/competitions/{id}/edit"), "form.form-sheet", new() { ["Title"] = "Edited Title" })).Shows("Competition updated.", "Edited Title");
        (await staff.Open($"/staff/competitions/{id}/history")).Shows("Title: Edit Me → Edited Title");
        (await staff.Send(await staff.Open($"/staff/competitions/{id}/awards/new"), "form.form-sheet",
            new() { ["AwardName"] = "Special Prize", ["Rank"] = "3", ["Quantity"] = "1", ["PrizeValue"] = "50" })).Shows("Special Prize");
        (await staff.Send(await staff.Open($"/staff/competitions/{id}"), "form[action$='/delete']:not([action*='awards'])")).Shows("Competition deleted.");

        var withEntries = await site.Db(db => db.Competitions.Where(c => c.Title == "Colors of Autumn").Select(c => c.Id).SingleAsync());
        var details = await staff.Open($"/staff/competitions/{withEntries}");
        await staff.Send(created, "form[action$='/logout']", new());   // the token of this session, read before it ends
        site.Forget("staff01");
        staff = await site.As("staff01");
        var token = Token(await staff.Open("/staff/customers/new"));
        await staff.Http.PostAsync($"/staff/competitions/{withEntries}/delete", new FormUrlEncodedContent([new("__RequestVerificationToken", token)]));
        Assert.True(await site.Db(db => db.Competitions.AnyAsync(c => c.Id == withEntries)), details.Text);
    }

    /// <summary>TC-M06-12, TC-M06-13, TC-M06-14, TC-M07-08: an entry is changed before the deadline by its owner only, and closed afterwards.</summary>
    [Fact]
    public async Task Entry_EditDeleteAndDeadline()
    {
        var id = await NewCompetitionAsync("Entry Rules");
        var owner = await site.As("student05");
        var entry = await EnterAsync("student05", id, "Entry Rules", 1);
        var other = await site.As("student06");

        foreach (var path in new[] { $"/student/submissions/{entry}", $"/student/submissions/{entry}/edit", $"/files/submissions/{entry}" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await other.Try(path)).Status);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await (await site.As("teacher01")).Try($"/teacher/submissions/{entry}")).Status);

        (await owner.Send(await owner.Open($"/student/submissions/{entry}/edit"), "form.form-sheet", new() { ["Title"] = "New Title" },
            ("NewImages", "extra.png", "image/png", TestImages.Create(700, 700, SKEncodedImageFormat.Png)))).Shows("has been updated", "New Title");
        Assert.Equal(3, await site.Db(db => db.SubmissionImages.CountAsync(i => i.SubmissionId == entry)));

        await CloseAsync(id);
        var page = await owner.Open($"/student/submissions/{entry}");
        Assert.DoesNotContain($"/student/submissions/{entry}/edit", page.Html);
        var token = Token(await owner.Open("/profile/change-password"));
        await owner.Http.PostAsync($"/student/submissions/{entry}/delete", new FormUrlEncodedContent([new("__RequestVerificationToken", token)]));
        Assert.True(await site.Db(db => db.Submissions.AnyAsync(s => s.Id == entry)));
        // TC-M06-10: a new entry is refused as well
        (await other.Try($"/student/submissions/new?competitionId={id}")).Shows("deadline has passed");
    }

    // ------------------------------------------------------------------ steps

    private Task<EntryStatus> StatusOf(long entry) => site.Db(db => db.ExhibitionEntries.Where(e => e.Id == entry).Select(e => e.Status).SingleAsync());

    private static string Token(Page page) => page.Document.QuerySelector("main input[name=__RequestVerificationToken]")!.GetAttribute("value")!;

    /// <summary>Competition with two judges, two prizes, two graded entries (87.5 and 60) and published results.</summary>
    private async Task<(long Id, long[] Entries)> PublishedCompetitionAsync(string title)
    {
        var id = await NewCompetitionAsync(title);
        long[] entries = [await EnterAsync("student05", id, title, 1), await EnterAsync("student06", id, title, 2)];
        await CloseAsync(id);

        // Not graded yet: publishing is refused (TC-M08-04)
        var staff = await site.As("staff01");
        var details = await staff.Open($"/staff/competitions/{id}");
        if (details.Document.QuerySelector("form[action$='/publish']") != null) (await staff.Send(details, "form[action$='/publish']")).Shows("not been graded");

        await GradeAsync("teacher01", entries[0], 85m, 90m);
        await GradeAsync("teacher02", entries[0], 90m, 85m);
        await GradeAsync("teacher01", entries[1], 60m, 60m);
        await GradeAsync("teacher02", entries[1], 60m, 60m);

        details = (await staff.Open($"/staff/competitions/{id}")).Shows("87.5", "First Prize");
        (await staff.Send(details, "form[action$='/publish']", new() { ["ResultRemarks"] = "Well done" })).Shows("Results published");
        return (id, entries);
    }

    /// <summary>Creates the competition with the form, then opens it for entries.</summary>
    private async Task<long> NewCompetitionAsync(string title)
    {
        var staff = await site.As("staff01");
        var page = await staff.Send(await staff.Open("/staff/competitions/new"), "form.form-sheet", await CompetitionValuesAsync(staff, title),
            ("CoverImage", "cover.webp", "image/webp", TestImages.Create(800, 600, SKEncodedImageFormat.Webp)));
        page.Shows("Competition created with 2 awards", title);
        var id = page.Id;
        await site.ShiftAsync(id, -5);
        return id;
    }

    /// <summary>Typed values of a correct competition form: opens in 3 days, closes in 10.</summary>
    private async Task<Dictionary<string, string?>> CompetitionValuesAsync(Browser staff, string title)
    {
        var (judges, criteria) = await site.Db(async db => (
            await db.StaffProfiles.Where(s => s.Account.Username == "teacher01" || s.Account.Username == "teacher02").OrderBy(s => s.Account.Username).Select(s => s.Id).ToListAsync(),
            await db.GradingCriteria.Where(c => c.Active).OrderBy(c => c.Id).Take(2).Select(c => c.Id).ToListAsync()));
        return new()
        {
            ["Title"] = title, ["Description"] = "<p>Paint a garden.</p>", ["Rules"] = "<p>One entry each.</p>",
            ["AnnouncedDate"] = Day(1), ["StartDate"] = Day(3), ["EndDate"] = Day(10), ["GradingStartDate"] = Day(11), ["GradingEndDate"] = Day(20), ["ResultsDate"] = Day(22),
            ["AutoPublish"] = "false",
            ["JudgeIds[0]"] = judges[0].ToString(), ["JudgeIds[1]"] = judges[1].ToString(), ["ChairId"] = judges[0].ToString(),
            ["Criteria[0].CriterionId"] = criteria[0].ToString(), ["Criteria[0].Weight"] = "50", ["Criteria[1].CriterionId"] = criteria[1].ToString(), ["Criteria[1].Weight"] = "50",
            ["Awards.Index"] = null, ["Awards[0].Rank"] = "1", ["Awards[0].AwardName"] = "First Prize", ["Awards[0].PrizeValue"] = "300", ["Awards[0].Quantity"] = "1",
            ["Awards[1].Rank"] = "2", ["Awards[1].AwardName"] = "Second Prize", ["Awards[1].PrizeValue"] = "200", ["Awards[1].Quantity"] = "1",
        };
    }

    /// <summary>From "open" to "grading": the deadline passed, grading has started.</summary>
    private Task<int> CloseAsync(long id) => site.ShiftAsync(id, -8);

    /// <summary>A student enters with two pictures.</summary>
    private async Task<long> EnterAsync(string student, long competition, string title, int number)
    {
        var browser = await site.As(student);
        var count = await site.Db(db => db.Submissions.CountAsync(s => s.CompetitionId == competition));
        var page = await browser.Send(await browser.Open($"/student/submissions/new?competitionId={competition}"), "form.form-sheet",
            new() { ["Title"] = $"Painting {number} of {title}", ["TextType"] = "POEM", ["TextContent"] = "<p>Line one<br>Line two</p>", ["Description"] = "<p>My garden</p>", ["CoverIndex"] = "1" },
            ("Images", "ok_small.jpg", "image/jpeg", TestImages.Create(800, 700)), ("Images", "tên lạ & #.PNG", "image/png", TestImages.Create(700, 700, SKEncodedImageFormat.Png)));
        page.Shows("has been submitted");
        Assert.Equal(count + 1, await site.Db(db => db.Submissions.CountAsync(s => s.CompetitionId == competition)));
        return await site.Db(db => db.Submissions.Where(s => s.CompetitionId == competition).MaxAsync(s => s.Id));
    }

    /// <summary>A judge scores both criteria; a missing or impossible score is refused first (TC-M07-04).</summary>
    private async Task GradeAsync(string teacher, long entry, decimal first, decimal second)
    {
        var browser = await site.As(teacher);
        var form = await browser.Open($"/teacher/evaluations/{entry}");
        await browser.Send(form, "form[data-grading-form]", new() { ["Form.Scores[0].Score"] = "101", ["Form.Scores[1].Score"] = "" });
        Assert.False(await site.Db(db => db.JudgeEvaluations.AnyAsync(e => e.SubmissionId == entry && e.Judge.Account.Username == teacher)));
        (await browser.Send(form, "form[data-grading-form]", new()
        {
            ["Form.Scores[0].Score"] = Money(first), ["Form.Scores[1].Score"] = Money(second), ["Form.PositivePoints"] = "<p>Good light</p>",
        })).Shows("Evaluation saved.");
    }

    private async Task<long> NewExhibitionAsync(string name)
    {
        var staff = await site.As("staff01");
        return (await staff.Send(await staff.Open("/staff/exhibitions/new"), "form.form-sheet",
            new() { ["Name"] = name, ["Venue"] = "Hall", ["City"] = "Hue", ["StartDate"] = Day(20), ["EndDate"] = Day(25) })).Shows("Exhibition created.").Id;
    }
}
