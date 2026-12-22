using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using InstituteOfFineArts.Tests;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>The JSON API as the mobile app calls it, with a real token.</summary>
[Collection(SiteCollection.Name)]
public sealed class MobileApiTests(Site site)
{
    private async Task<HttpClient> SignIn(string username, string password)
    {
        var client = site.Guest().Http;
        var answer = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await Json(answer)).GetProperty("token").GetString());
        return client;
    }

    private static Task<JsonElement> Json(HttpResponseMessage answer) => answer.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Every list and detail a screen of the app opens answers with data.</summary>
    [Theory]
    [InlineData("student04", "Student@123", "/api/student/dashboard", "/api/my/submissions", "/api/student/exhibitions", "/api/student/exhibition-entries", "/api/student/eligible-submissions", "/api/student/invitations", "/api/student/exhibition-offers")]
    [InlineData("staff02", "Staff@123", "/api/staff/dashboard", "/api/staff/awarding/competitions", "/api/staff/awarding/competitions/1", "/api/staff/awarding/competitions/1/candidates", "/api/staff/exhibitions", "/api/staff/exhibitions/1", "/api/staff/exhibition-entries", "/api/staff/exhibition-entries/1", "/api/staff/eligible-submissions", "/api/staff/customers", "/api/staff/exhibitions/2/invitations", "/api/staff/exhibitions/2/invitation-candidates", "/api/staff/exhibitions/2/pool")]
    [InlineData("teacher02", "Teacher@123", "/api/staff/competitions", "/api/staff/competitions/1/submissions")]
    public async Task ScreensOfTheApp(string username, string password, params string[] paths)
    {
        using var client = await SignIn(username, password);
        foreach (var path in (string[])[.. paths, "/api/auth/me", "/api/home", "/api/competitions", "/api/competitions/1", "/api/competitions/1/awards", "/api/gallery", "/api/gallery/categories", "/api/notifications", "/api/notifications/unread-count"])
        {
            var answer = await client.GetAsync(path);
            Assert.True(answer.IsSuccessStatusCode, $"{username}: {path} → {(int)answer.StatusCode} {await answer.Content.ReadAsStringAsync()}");
        }
        Assert.True((await client.PostAsync("/api/notifications/read-all", null)).IsSuccessStatusCode);
    }

    /// <summary>TC-M06-01 on the app: submit, change, open the picture, delete; another student gets nothing.</summary>
    [Fact]
    public async Task Submission_FromTheApp()
    {
        using var client = await SignIn("student08", "Student@123");
        using var other = await SignIn("student06", "Student@123");
        var competition = await site.Db(db => db.Competitions.Where(c => c.Title == "Deadline Today" || c.Title == "Colors of Autumn")
            .Where(c => c.Submissions.All(s => s.Student.Account.Username != "student08")).Select(c => c.Id).FirstAsync());

        MultipartFormDataContent Form(string title, byte[]? picture)
        {
            var form = new MultipartFormDataContent { { new StringContent(title), "Title" }, { new StringContent("Poem"), "TextType" }, { new StringContent("Two lines"), "TextContent" }, { new StringContent("From the app"), "Description" } };
            if (picture != null)
            {
                var file = new ByteArrayContent(picture);
                file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
                form.Add(file, "Images", "photo.jpg");
            }
            return form;
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/competitions/{competition}/submissions", Form("No picture", null))).StatusCode);
        var created = await client.PostAsync($"/api/competitions/{competition}/submissions", Form("App painting", TestImages.Create(700, 700)));
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var id = (await Json(created)).GetProperty("id").GetInt64();

        Assert.True((await client.GetAsync($"/api/submissions/{id}")).IsSuccessStatusCode);
        Assert.Equal("image/jpeg", (await client.GetAsync($"/api/submissions/{id}/image?thumb=true")).Content.Headers.ContentType!.MediaType);
        Assert.True((await client.GetAsync($"/api/competitions/{competition}/my-submission")).IsSuccessStatusCode);
        foreach (var path in new[] { $"/api/submissions/{id}", $"/api/submissions/{id}/image" }) Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/submissions/{id}")).StatusCode);

        Assert.True((await client.PutAsync($"/api/submissions/{id}", Form("New name", null))).IsSuccessStatusCode);
        Assert.Equal("New name", await site.Db(db => db.Submissions.Where(s => s.Id == id).Select(s => s.Title).SingleAsync()));
        Assert.True((await client.DeleteAsync($"/api/submissions/{id}")).IsSuccessStatusCode);
        Assert.False(await site.Db(db => db.Submissions.AnyAsync(s => s.Id == id)));
    }

    /// <summary>TC-M01-03, TC-M08-05, TC-M07-10 on the API: wrong password 401; awards by hand and grading by staff are refused.</summary>
    [Fact]
    public async Task Refusals()
    {
        using var guest = site.Guest().Http;
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/auth/login", new { username = "student01", password = "wrong" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync("/api/nothing")).StatusCode);
        using var staff = await SignIn("staff02", "Staff@123");
        Assert.False((await staff.PostAsJsonAsync("/api/staff/awarding/competitions/1/awards", new { competitionAwardId = 1, submissionId = 1 })).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PutAsJsonAsync("/api/staff/submissions/1/evaluation", new { })).StatusCode);
    }

    /// <summary>Exhibition managed from the app: create, change, cancel with a reason, delete.</summary>
    [Fact]
    public async Task Exhibition_FromTheApp()
    {
        using var staff = await SignIn("staff02", "Staff@123");
        object Body(string name, string? rowVersion = null) => new { name, rowVersion, venue = "Hall", city = "Hue", startDate = DateTime.Today.AddDays(40).ToString("yyyy-MM-dd"), endDate = DateTime.Today.AddDays(45).ToString("yyyy-MM-dd") };
        Assert.Equal(HttpStatusCode.BadRequest, (await staff.PostAsJsonAsync("/api/staff/exhibitions", Body(""))).StatusCode);
        var created = await staff.PostAsJsonAsync("/api/staff/exhibitions", Body("App Exhibition"));
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var exhibition = await Json(created);
        var id = exhibition.GetProperty("id").GetInt64();
        Assert.Equal(HttpStatusCode.Conflict, (await staff.PutAsJsonAsync($"/api/staff/exhibitions/{id}", Body("Stale", "AAAAAAAAAAA="))).StatusCode);
        Assert.True((await staff.PutAsJsonAsync($"/api/staff/exhibitions/{id}", Body("App Exhibition 2", exhibition.GetProperty("rowVersion").GetString()))).IsSuccessStatusCode);
        Assert.False((await staff.PostAsJsonAsync($"/api/staff/exhibitions/{id}/cancel", new { reason = "" })).IsSuccessStatusCode);
        Assert.True((await staff.DeleteAsync($"/api/staff/exhibitions/{id}")).IsSuccessStatusCode);
    }
}
