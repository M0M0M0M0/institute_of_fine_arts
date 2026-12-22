using System.Net;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>NFR-08: public pages are kept in memory for guests, never at the price of an old or a wrong page.</summary>
[Collection(SiteCollection.Name)]
public sealed class PublicPageTests(Site site)
{
    /// <summary>The second guest gets the kept page; a change by the staff is seen at once.</summary>
    [Fact]
    public async Task Guests_ShareAPage_UntilSomethingChanges()
    {
        using var first = site.Guest();
        using var second = site.Guest();
        foreach (var path in new[] { "/", "/gallery/all?Sort=Title", "/exhibitions", "/competitions/search?Keyword=a", "/competitions/1", "/api/home" })
        {
            await first.Http.GetAsync(path);
            Assert.True(IsKept(await second.Http.GetAsync(path)), path);
        }

        var staff = await site.As("staff01");
        (await staff.Send(await staff.Open("/staff/exhibitions/new"), "form.form-sheet", new()
        {
            ["Name"] = "Fresh Exhibition", ["Venue"] = "Hall", ["City"] = "Hue", ["StartDate"] = Day(1), ["EndDate"] = Day(2),
        })).Shows("Exhibition created.");
        (await second.Open("/exhibitions?Keyword=Fresh")).Shows("Fresh Exhibition");
        Assert.False(IsKept(await second.Http.GetAsync("/exhibitions")));
    }

    /// <summary>A signed-in user's page (name, menu) is neither kept nor replaced by the guests' one.</summary>
    [Fact]
    public async Task SignedIn_NeverShared()
    {
        var student = await site.As("student01");
        using var guest = site.Guest();
        await guest.Open("/gallery");
        var own = await student.Open("/gallery");
        Assert.False(IsKept(own.Response));
        Assert.Contains("/logout", own.Html);
        Assert.DoesNotContain("/logout", (await guest.Open("/gallery")).Html);
    }

    /// <summary>Pages and JSON are sent compressed.</summary>
    [Fact]
    public async Task Answers_AreCompressed()
    {
        using var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.None }) { BaseAddress = site.Address };
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        foreach (var path in new[] { "/", "/api/competitions" })
        {
            Assert.Equal("br", Assert.Single((await client.GetAsync(path)).Content.Headers.ContentEncoding));
        }
    }

    /// <summary>The cache adds an Age header to what it gives out.</summary>
    private static bool IsKept(HttpResponseMessage response) => response.Headers.Age != null;

    private static string Day(int days) => DateTime.Today.AddDays(days).ToString("yyyy-MM-dd");
}
