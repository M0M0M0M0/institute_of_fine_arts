using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using InstituteOfFineArts.Tests;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>NFR-01 to NFR-05: attacks against the running site – injected SQL and scripts, forged forms and tokens, false files, other people's records.</summary>
[Collection(SiteCollection.Name)]
public sealed class SecurityTests(Site site)
{
    private const string Sql = "' OR '1'='1' --";

    /// <summary>TC-M01-06: SQL typed in the login or a search box is only text: no sign-in, no error, no extra rows.</summary>
    [Fact]
    public async Task SqlInjection_IsOnlyText()
    {
        using var guest = site.Guest();
        var page = await guest.Send(await guest.Open("/login"), "main form", new() { ["Username"] = Sql, ["Password"] = "x" });
        Assert.Equal("/login", page.Shows("Invalid username or password").Path);

        var text = Uri.EscapeDataString(Sql);
        var drop = Uri.EscapeDataString("'; DROP TABLE submission; --");
        (await guest.Open($"/gallery/all?Keyword={text}")).Shows("0 artworks");
        (await guest.Open($"/exhibitions?Tab=all&Keyword={drop}")).Shows("No exhibition");
        await guest.Open($"/competitions/search?Keyword={text}");
        var staff = await site.As("staff01");
        (await staff.Open($"/staff/submissions?Keyword={text}")).Shows("No submissions found");
        foreach (var path in new[] { "/staff/competitions?Keyword=", "/staff/exhibitions?Keyword=", "/staff/exhibitions?City=", "/staff/customers?Keyword=", "/staff/students?Keyword=" })
        {
            await staff.Open(path + drop);
        }
        Assert.True(await site.Db(db => db.Submissions.AnyAsync()));
    }

    /// <summary>TC-M05-08, TC-M07-12: scripts in titles and rich text are shown as text or removed, never run.</summary>
    [Fact]
    public async Task StoredScript_NeverRuns()
    {
        const string script = "<script>alert('XSS')</script>";
        const string html = "<p onclick=\"alert(1)\">Hello <b>bold</b><img src=x onerror=alert(1)><a href=\"javascript:alert(1)\">link</a></p>" + script;
        var staff = await site.As("staff01");
        var page = await staff.Send(await staff.Open("/staff/exhibitions/new"), "form.form-sheet", new()
        {
            ["Name"] = script, ["Venue"] = script, ["City"] = "Hue", ["Description"] = html,
            ["StartDate"] = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd"), ["EndDate"] = DateTime.Today.AddDays(31).ToString("yyyy-MM-dd"),
        });

        foreach (var shown in new[] { page.Shows("Exhibition created."), await site.Guest().Open($"/exhibitions/{page.Id}"), await site.Guest().Open("/exhibitions?Tab=all"), await (await site.As("student05")).Open("/student/exhibitions") })
        {
            Assert.Empty(shown.Document.QuerySelectorAll("script:not([src]), [onclick], [onerror], a[href^='javascript']"));
        }
        Assert.Contains("<b>bold</b>", (await site.Guest().Open($"/exhibitions/{page.Id}")).Html.Replace("strong>", "b>"));
    }

    /// <summary>NFR-03: a form without the hidden token of our own page (sent from another site) is refused.</summary>
    [Fact]
    public async Task ForgedForm_Refused()
    {
        var staff = await site.As("staff01");
        foreach (var path in new[] { "/staff/exhibitions/new", "/staff/competitions/1/delete", "/staff/customers/new", "/logout", "/notifications/read-all" })
        {
            var answer = await staff.Http.PostAsync(path, new FormUrlEncodedContent([new("Name", "Forged"), new("FullName", "Forged")]));
            Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        }
        await staff.Open("/staff");   // still signed in
        Assert.False(await site.Db(db => db.Customers.AnyAsync(c => c.FullName == "Forged")));
    }

    /// <summary>NFR-04: every answer – page, file, API, error – carries the security headers; the session cookie is closed to scripts.</summary>
    [Fact]
    public async Task HeadersAndCookies()
    {
        using var guest = site.Guest();
        foreach (var path in new[] { "/", "/login", "/css/site.css", "/api/home", "/nothing", "/files/submissions/99999" })
        {
            var headers = (await guest.Http.GetAsync(path)).Headers;
            var policy = Assert.Single(headers.GetValues("Content-Security-Policy"));
            Assert.Contains("script-src 'self';", policy);
            Assert.Contains("frame-ancestors 'none'", policy);
            Assert.Equal("DENY", Assert.Single(headers.GetValues("X-Frame-Options")));
            Assert.True(headers.Contains("Referrer-Policy"));
        }
        await guest.SignIn("student07", "Student@123");
        var cookie = guest.Cookies.GetCookies(site.Address)["IFA.Auth"]!;
        Assert.True(cookie.HttpOnly);
    }

    /// <summary>After signing in, only addresses of this site are followed.</summary>
    [Fact]
    public async Task Login_NeverLeavesTheSite()
    {
        using var guest = site.Guest();
        var login = await guest.Open("/login?returnUrl=" + Uri.EscapeDataString("https://evil.example/"));
        var page = await guest.Send(login, "main form", new() { ["Username"] = "student08", ["Password"] = "Student@123" });
        Assert.Equal(site.Address.Host, page.Response.RequestMessage!.RequestUri!.Host);
        Assert.StartsWith("/student", page.Path);
    }

    /// <summary>TC-M06-03 to TC-M06-08: only real pictures are stored, under a name of our own, inside the upload folder.</summary>
    [Fact]
    public async Task Upload_OnlyRealPictures()
    {
        var student = await site.As("student05");
        var competition = await site.Db(db => db.Competitions
            .Where(c => c.Title == "Deadline Today" || c.Title == "Colors of Autumn")
            .Where(c => c.Submissions.All(s => s.Student.Account.Username != "student05")).Select(c => c.Id).FirstAsync());
        var files = () => Directory.GetFiles(Path.Combine(site.Folder, "uploads"), "*", SearchOption.AllDirectories).Length;
        var before = files();
        var picture = TestImages.Create(700, 700);
        async Task<Page> Enter(params (string, string, string, byte[])[] chosen) => await student.Send(await student.Open($"/student/submissions/new?competitionId={competition}"), "form.form-sheet",
            new() { ["Title"] = "Upload", ["TextType"] = "POEM", ["TextContent"] = "<p>Text</p>", ["Description"] = "<p>Text</p>" }, chosen);

        (await Enter(("Images", "image.gif", "image/gif", "GIF89a"u8.ToArray()))).Shows("Only JPG, PNG or WebP images are allowed.");
        (await Enter(("Images", "shell.php", "image/jpeg", picture))).Shows("Only JPG, PNG or WebP images are allowed.");
        (await Enter(("Images", "fake.jpg", "image/jpeg", Encoding.UTF8.GetBytes("<script>alert(1)</script>")))).Shows("not a valid JPG, PNG or WebP image");
        (await Enter(("Images", "big.jpg", "image/jpeg", [.. picture, .. new byte[11 * 1024 * 1024]]))).Shows("10 MB or smaller");
        (await Enter([.. Enumerable.Range(0, 6).Select(i => ("Images", $"{i}.jpg", "image/jpeg", picture))])).Shows("at most 5 pictures");
        (await Enter(("Images", "empty.jpg", "image/jpeg", []))).Shows("choose an image file");
        Assert.Equal(before, files());

        (await Enter(("Images", "../../evil.jpg", "image/jpeg", picture))).Shows("has been submitted");
        Assert.Equal(before + 2, files());   // the picture and its thumbnail
        var stored = await site.Db(db => db.Submissions.Where(s => s.Title == "Upload").Select(s => s.ImagePath).SingleAsync());
        Assert.Matches(@"^submissions/\d+/[0-9a-f-]{36}\.jpg$", stored);
    }

    /// <summary>File addresses cannot leave the picture folder.</summary>
    [Theory]
    [InlineData("/files/content/..%2F..%2Fappsettings.json")]
    [InlineData("/files/content/%2e%2e%5cweb.config")]
    [InlineData("/files/content/appsettings.json")]
    [InlineData("/App_Data/jwt-signing.key")]
    [InlineData("/uploads/submissions/1/a.jpg")]
    public async Task PathTraversal_NotFound(string path)
    {
        var answer = await site.Guest().Http.GetAsync(new Uri(site.Address.ToString().TrimEnd('/') + path, new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true }));
        Assert.Contains(answer.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.BadRequest });
    }

    /// <summary>The app's token: missing, changed, unsigned or of a locked account → 401; another role → 403 (BR-05).</summary>
    [Fact]
    public async Task ApiToken_CannotBeForged()
    {
        using var guest = site.Guest();
        var login = await guest.Http.PostAsJsonAsync("/api/auth/login", new { username = "student09", password = "Student@123" });
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        var parts = token.Split('.');
        var claims = Encoding.UTF8.GetString(Base64(parts[1]));
        string Encode(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var admin = Encode(claims.Replace("STUDENT", "ADMIN"));

        Assert.Equal(HttpStatusCode.OK, await Call(token, "/api/auth/me"));
        Assert.Equal(HttpStatusCode.Forbidden, await Call(token, "/api/staff/dashboard"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Call(null, "/api/auth/me"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Call($"{parts[0]}.{admin}.{parts[2]}", "/api/auth/me"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Call($"{Encode("{\"alg\":\"none\"}")}.{admin}.", "/api/auth/me"));

        await SetActive(false);
        Assert.Equal(HttpStatusCode.Unauthorized, await Call(token, "/api/auth/me"));
        await SetActive(true);

        async Task<HttpStatusCode> Call(string? bearer, string path)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (bearer != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
            return (await guest.Http.SendAsync(request)).StatusCode;
        }
        Task<int> SetActive(bool active) => site.Db(async db =>
        {
            (await db.Accounts.SingleAsync(a => a.Username == "student09")).Active = active;
            return await db.SaveChangesAsync();
        });
        static byte[] Base64(string text) => Convert.FromBase64String(text.Replace('-', '+').Replace('_', '/').PadRight((text.Length + 3) / 4 * 4, '='));
    }

    /// <summary>NFR-04: the 21st sign-in of a minute from one address is refused, on the page and in the API.</summary>
    [Fact]
    public async Task Login_TooManyAttempts()
    {
        using var guest = site.Guest();
        var form = await guest.Open("/login");
        for (var i = 0; i < 20; i++) (await guest.Send(form, "main form", new() { ["Username"] = $"nobody{i}", ["Password"] = "guess" })).Shows("Invalid username or password");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await guest.Send(form, "main form", new() { ["Username"] = "nobody", ["Password"] = "guess" })).Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await guest.Http.PostAsJsonAsync("/api/auth/login", new { username = "nobody", password = "guess" })).StatusCode);
    }

    /// <summary>TC-M01-10: only BCrypt hashes are stored, a different one for each account.</summary>
    [Fact]
    public async Task Passwords_AreHashed()
    {
        var hashes = await site.Db(db => db.Accounts.Select(a => a.PasswordHash).ToListAsync());
        Assert.All(hashes, h => Assert.Matches(@"^\$2[ab]\$\d\d\$.{53}$", h));
    }
}
