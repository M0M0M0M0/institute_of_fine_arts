using System.Text.RegularExpressions;
using InstituteOfFineArts.Tests;
using InstituteOfFineArts.Web.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>
/// The site in a real browser (Playwright, the Edge already on the computer): mouse, keyboard, text editor, dialogs.
/// Set IFA_SHOW_BROWSER=1 to watch it work.
/// </summary>
[Collection(SiteCollection.Name)]
public sealed class WebAutomationTests(Site site) : IAsyncLifetime
{
    private readonly List<string> _problems = [];

    private IPlaywright _playwright = null!;

    private IBrowser _browser = null!;

    private int _visitors;

    public async Task InitializeAsync()
    {
        var show = Environment.GetEnvironmentVariable("IFA_SHOW_BROWSER") == "1";
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Channel = "msedge", Headless = !show, SlowMo = show ? 400 : 0 });
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    /// <summary>A browser window of its own; script errors and blocked content are noted as problems.</summary>
    private async Task<IPage> OpenAsync(string? username = null, int width = 1366, int height = 850)
    {
        var context = await _browser.NewContextAsync(new()
        {
            BaseURL = site.Address.ToString(), ViewportSize = new() { Width = width, Height = height },
            ExtraHTTPHeaders = new Dictionary<string, string> { ["X-Forwarded-For"] = $"10.9.{Random.Shared.Next(250)}.{++_visitors}" },
        });
        context.SetDefaultTimeout(10_000);
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => _problems.Add($"{page.Url}: {error}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error") _problems.Add($"{page.Url}: {message.Text}");
        };
        if (username != null)
        {
            await page.GotoAsync("/login");
            await page.GetByLabel("Username").FillAsync(username);
            await page.GetByLabel("Password", new() { Exact = true }).FillAsync(char.ToUpper(username[0]) + username[1..^2] + "@123");
            await page.GetByRole(AriaRole.Button, new() { Name = "Sign In" }).ClickAsync();
            await page.WaitForURLAsync(url => !url.Contains("/login"));
        }
        return page;
    }

    private static string Day(int fromToday) => DateTimeHelper.Today.AddDays(fromToday).ToString("yyyy-MM-dd");

    private static FilePayload Picture(string name) => new() { Name = name, MimeType = "image/jpeg", Buffer = TestImages.Create(900, 700) };

    /// <summary>Types in a rich text box (TinyMCE keeps the text in a frame).</summary>
    private static async Task WriteAsync(IPage page, string field, string text)
    {
        var body = page.FrameLocator($"iframe#{field.Replace('.', '_')}_ifr").Locator("body");
        await body.ClickAsync();
        await body.PressSequentiallyAsync(text);
    }

    private static Task ConfirmAsync(IPage page) => page.Locator(".swal2-confirm").ClickAsync();

    /// <summary>The whole story with the mouse: competition → entry → grades → results → exhibition → sale → public page.</summary>
    [Fact]
    public async Task WholeStory()
    {
        // Staff create the competition
        var staff = await OpenAsync("staff02");
        await staff.GotoAsync("/staff/competitions/new");
        await staff.GetByLabel("Title", new() { Exact = true }).FillAsync("Robot Painting Day");
        await WriteAsync(staff, "Description", "Paint your favourite robot.");
        foreach (var (field, day) in new[] { ("AnnouncedDate", 1), ("StartDate", 3), ("EndDate", 10), ("GradingStartDate", 11), ("GradingEndDate", 20), ("ResultsDate", 22) })
        {
            await staff.Locator($"[name={field}]").FillAsync(Day(day));
        }
        await staff.Locator("#AutoPublish").UncheckAsync();
        var judge = await site.Db(db => db.StaffProfiles.Where(s => s.Account.Username == "teacher02").Select(s => s.Id).SingleAsync());
        await staff.Locator($"#judge-{judge}").CheckAsync();
        if (await staff.Locator("[data-criteria-list] [data-criterion-row]").CountAsync() == 0) await staff.Locator("[data-criterion-add]").ClickAsync();
        while (await staff.Locator("[data-criteria-list] [data-criterion-row]").CountAsync() > 1) await staff.Locator("[data-criteria-list] [data-criterion-remove]").Last.ClickAsync();
        await staff.Locator("[data-criteria-list] select").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await staff.Locator("[data-criteria-list] [data-criterion-weight]").FillAsync("100");
        if (await staff.Locator("[data-award-list] [data-award-row]").CountAsync() == 0) await staff.Locator("[data-award-add]").ClickAsync();
        var award = staff.Locator("[data-award-list] [data-award-row]").First;
        await award.GetByLabel("Rank", new() { Exact = true }).FillAsync("1");
        await award.GetByLabel("Award name").FillAsync("Golden Robot");
        await award.GetByLabel("Prize value").FillAsync("100");
        await staff.Locator("form.form-sheet button[type=submit]").ClickAsync();
        await Expect(staff).ToHaveURLAsync(new Regex(@"/staff/competitions/\d+$"));
        await Expect(staff.Locator("main")).ToContainTextAsync("Golden Robot");
        var competition = long.Parse(staff.Url.Split('/')[^1]);

        // It opens: a student enters
        await site.ShiftAsync(competition, -5);
        var student = await OpenAsync("student07");
        await student.GotoAsync($"/student/submissions/new?competitionId={competition}");
        await student.Locator("[name=Images]").SetInputFilesAsync([Picture("robot.jpg"), Picture("detail.jpg")]);
        await student.GetByLabel("Title", new() { Exact = true }).FillAsync("My Robot");
        await student.GetByText("Poem", new() { Exact = true }).Last.ClickAsync();
        await WriteAsync(student, "TextContent", "A robot in the rain");
        await WriteAsync(student, "Description", "Oil on canvas");
        await student.Locator("form.form-sheet button[type=submit]").ClickAsync();
        await Expect(student).ToHaveURLAsync(new Regex(@"/student/submissions/\d+$"));
        var entry = long.Parse(student.Url.Split('/')[^1]);

        // It closes: the judge grades, the average is shown while typing
        await site.ShiftAsync(competition, -8);
        var teacher = await OpenAsync("teacher02");
        await teacher.GotoAsync($"/teacher/evaluations/{entry}");
        await teacher.Locator("#score-0").FillAsync("91");
        await WriteAsync(teacher, "Form.PositivePoints", "Lovely light");
        await teacher.GetByRole(AriaRole.Button, new() { Name = "Save my grade" }).ClickAsync();
        await Expect(teacher.Locator("main")).ToContainTextAsync("91");
        await Expect(teacher.Locator("body")).ToContainTextAsync("Evaluation saved.");

        // Staff publish: the dialog asks first
        await staff.GotoAsync($"/staff/competitions/{competition}");
        await staff.Locator("form[action$='/publish'] button[type=submit]").ClickAsync();
        await ConfirmAsync(staff);
        await Expect(staff.Locator("main")).ToContainTextAsync("Results published");

        // Exhibition: staff create it, the student proposes, staff accept
        await staff.GotoAsync("/staff/exhibitions/new");
        await staff.Locator("[name=Name]").FillAsync("Robot Exhibition");
        await staff.Locator("[name=Venue]").FillAsync("Town Hall");
        await staff.Locator("[name=City]").FillAsync("Da Nang");
        await staff.Locator("[name=StartDate]").FillAsync(Day(2));
        await staff.Locator("[name=EndDate]").FillAsync(Day(8));
        await staff.Locator("form.form-sheet button[type=submit]").ClickAsync();
        await Expect(staff).ToHaveURLAsync(new Regex(@"/staff/exhibitions/\d+$"));
        var exhibition = long.Parse(staff.Url.Split('/')[^1]);
        await student.GotoAsync($"/student/exhibition-entries/new?exhibitionId={exhibition}");
        await student.Locator("[name=SubmissionId]").SelectOptionAsync(entry.ToString());
        await student.Locator("[name=AskingPrice]").FillAsync("150");
        await student.Locator("form.form-sheet button[type=submit]").ClickAsync();
        await Expect(student.Locator("main")).ToContainTextAsync("has been proposed");
        var show = await site.Db(db => db.ExhibitionEntries.Where(e => e.ExhibitionId == exhibition).Select(e => e.Id).SingleAsync());
        await staff.GotoAsync($"/staff/exhibition-entries/{show}");
        await staff.Locator("form[action$='/accept'] button[type=submit]").ClickAsync();
        if (await staff.Locator("form[action$='/accept'][data-confirm]").CountAsync() > 0) await ConfirmAsync(staff);
        await Expect(staff.Locator("form[action$='/accept']")).ToHaveCountAsync(0);

        // It opens: a customer buys
        await site.Db(async db =>
        {
            (await db.Exhibitions.SingleAsync(e => e.Id == exhibition)).StartDate = DateTimeHelper.Today;
            return await db.SaveChangesAsync();
        });
        await staff.GotoAsync($"/staff/exhibition-entries/{show}");
        await staff.Locator("[name='SoldForm.SoldPrice']").FillAsync("180");
        await staff.Locator("[name='SoldForm.SoldDate']").FillAsync(Day(0));
        await staff.Locator("[name='SoldForm.CustomerId']").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await staff.GetByRole(AriaRole.Button, new() { Name = "Mark as sold" }).ClickAsync();
        await ConfirmAsync(staff);
        await Expect(staff.Locator("form[action$='/paid']")).ToBeVisibleAsync();

        // Everyone sees the painting, its award and the sale
        var guest = await OpenAsync();
        await guest.GotoAsync($"/gallery/artworks/{entry}");
        await Expect(guest.Locator("main")).ToContainTextAsync("Golden Robot");
        await Expect(guest.Locator("main")).ToContainTextAsync("$180.00");
        await guest.GotoAsync($"/exhibitions/{exhibition}");
        await Expect(guest.Locator("main")).ToContainTextAsync("My Robot");

        Assert.True(_problems.Count == 0, string.Join("\n", _problems));
    }

    /// <summary>
    /// Pages with scripts (editor, charts, dialogs, sliders) run without an error and nothing is blocked by the security
    /// policy; on a phone no page is wider than the screen.
    /// </summary>
    [Theory]
    [InlineData(null, "/", "/competitions", "/competitions/1", "/gallery", "/gallery/all", "/gallery/artworks/1", "/exhibitions", "/exhibitions/1", "/login", "/forgot-password")]
    [InlineData("student06", "/student", "/student/competitions", "/student/submissions", "/student/awards", "/student/exhibitions", "/student/exhibition-entries", "/student/exhibition-offers", "/notifications", "/profile")]
    [InlineData("teacher03", "/teacher", "/teacher/competitions", "/teacher/submissions")]
    [InlineData("staff02", "/staff", "/staff/competitions", "/staff/competitions/1", "/staff/competitions/new", "/staff/submissions", "/staff/exhibitions", "/staff/exhibitions/new", "/staff/exhibition-entries/1", "/staff/customers", "/staff/awards", "/reports/rpt-01", "/reports/rpt-04", "/reports/rpt-05", "/reports/rpt-07")]
    [InlineData("admin01", "/admin", "/admin/staff", "/admin/staff/new", "/admin/students", "/admin/students/import", "/admin/grading", "/admin/results", "/admin/sales", "/admin/audit-log")]
    public async Task ScriptsRun_AndPagesFitAPhone(string? username, params string[] paths)
    {
        var page = await OpenAsync(username);
        foreach (var path in paths)
        {
            var answer = await page.GotoAsync(path, new() { WaitUntil = WaitUntilState.Load });
            Assert.True(answer!.Ok, $"{path} → {answer.Status}");
            await page.SetViewportSizeAsync(375, 800);
            // Charts are drawn again after the change of size, so the page gets a moment
            for (var i = 0; i < 20 && await WidthAsync() > 375; i++) await Task.Delay(100);
            if (await WidthAsync() is > 375 and var width) _problems.Add($"{path}: {width} px wide on a phone");
            await page.SetViewportSizeAsync(1366, 850);
        }
        Assert.True(_problems.Count == 0, string.Join("\n", _problems.Distinct()));

        Task<int> WidthAsync() => page.EvaluateAsync<int>("document.documentElement.scrollWidth");
    }

    /// <summary>TC-M05-02: the form checks in the browser and keeps the typed text; Cancel in the dialog changes nothing.</summary>
    [Fact]
    public async Task ChecksAndDialogs()
    {
        var admin = await OpenAsync("admin01");
        await admin.GotoAsync("/admin/students/new");
        await admin.Locator("[name=FullName]").FillAsync("Half Finished");
        await admin.Locator("form.form-sheet button[type=submit]").ClickAsync();
        await Expect(admin.Locator(".field-validation-error, .input-validation-error").First).ToBeVisibleAsync();
        Assert.EndsWith("/admin/students/new", admin.Url);
        await Expect(admin.Locator("[name=FullName]")).ToHaveValueAsync("Half Finished");

        var staff = await OpenAsync("staff02");
        var competition = await site.Db(db => db.Competitions.Where(c => !c.Submissions.Any()).Select(c => c.Id).FirstAsync());
        await staff.GotoAsync($"/staff/competitions/{competition}");
        await staff.Locator("form[action$='/delete'][data-confirm*='competition']").GetByRole(AriaRole.Button).ClickAsync();
        await staff.Locator(".swal2-cancel").ClickAsync();
        Assert.True(await site.Db(db => db.Competitions.AnyAsync(c => c.Id == competition)));
    }
}
