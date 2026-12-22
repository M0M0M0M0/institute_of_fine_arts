using System.Net;
using System.Text.RegularExpressions;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>Follows the links of the site like a curious visitor: every page and file each role can reach must open.</summary>
[Collection(SiteCollection.Name)]
public sealed partial class PagesTests(Site site)
{
    /// <summary>Pages of the same kind to open, e.g. three different competitions.</summary>
    private const int PerKind = 3;

    /// <summary>No link leads to an error, and no page holds a script the security policy would block.</summary>
    [Theory]
    [InlineData(null, "/", 25)]
    [InlineData("student01", "/student", 45)]
    [InlineData("teacher01", "/teacher", 30)]
    [InlineData("staff01", "/staff", 90)]
    [InlineData("admin01", "/admin", 50)]
    public async Task EveryLinkOpens(string? username, string home, int atLeast)
    {
        var browser = username == null ? site.Guest() : await site.As(username);
        var queue = new Queue<string>([home, "/"]);
        var kinds = new Dictionary<string, int>();
        var seen = new HashSet<string>(queue);
        var problems = new List<string>();
        var opened = 0;
        while (queue.TryDequeue(out var path))
        {
            var page = await browser.Try(path);
            opened++;
            if (page.Status != HttpStatusCode.OK)
            {
                problems.Add($"{path} → {(int)page.Status}");
                continue;
            }
            foreach (var script in page.Document.QuerySelectorAll("script:not([src]), [onclick], [onchange], [onsubmit], [onload], [onerror]"))
            {
                problems.Add($"{path}: inline script <{script.LocalName}>");
            }
            foreach (var link in page.Document.QuerySelectorAll("a[href^='/'], img[src^='/']").Select(a => (a.GetAttribute("href") ?? a.GetAttribute("src"))!.Split('#')[0]))
            {
                var kind = Numbers().Replace(link, "#");
                if (kind.StartsWith("//") || !seen.Add(link) || kinds.GetValueOrDefault(kind) >= PerKind) continue;
                kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
                queue.Enqueue(link);
            }
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.True(opened >= atLeast, $"only {opened} pages were reached");
    }

    /// <summary>TC-M11-05, TC-M11-06, TC-M07-10: the areas of the other roles are closed.</summary>
    [Theory]
    [InlineData("student01", "/staff/submissions", "/teacher", "/admin/staff", "/reports/rpt-01", "/teacher/evaluations/1")]
    [InlineData("teacher01", "/student", "/staff", "/admin/staff", "/staff/competitions/1/edit")]
    [InlineData("staff01", "/student", "/teacher", "/admin", "/teacher/evaluations/1", "/admin/students/new")]
    [InlineData("admin01", "/student", "/teacher", "/teacher/evaluations/1")]
    public async Task OtherAreasAreForbidden(string username, params string[] paths)
    {
        var browser = await site.As(username);
        foreach (var path in paths)
        {
            var page = await browser.Try(path);
            Assert.True(page.Status == HttpStatusCode.Forbidden, $"{username} opened {path}: {(int)page.Status}");
            page.Shows("permission");
        }
    }

    /// <summary>TC-M11-07: a guest is asked to sign in and then lands on the page they wanted.</summary>
    [Fact]
    public async Task Guest_SignsInFirst()
    {
        using var guest = site.Guest();
        foreach (var path in new[] { "/staff", "/teacher", "/admin", "/reports", "/notifications", "/profile" }) Assert.Equal("/login", (await guest.Open(path)).Path);

        var login = await guest.Open("/student/submissions");
        Assert.Equal("/login", login.Path);
        var page = await guest.Send(login, "main form", new() { ["Username"] = "student05", ["Password"] = "Student@123" });
        Assert.Equal("/student/submissions", page.Path);
    }

    /// <summary>Unknown pages and records end on the friendly 404 page.</summary>
    [Fact]
    public async Task Unknown_NotFound()
    {
        await AreMissing(site.Guest(), "/nothing", "/exhibitions/99999", "/gallery/artworks/99999", "/gallery/subject/Nothing", "/competitions/99999", "/files/submissions/99999");
        await AreMissing(await site.As("staff01"), "/staff/competitions/99999", "/staff/submissions/99999", "/staff/exhibitions/99999", "/staff/exhibition-entries/99999", "/staff/customers/99999", "/staff/students/99999", "/staff/team/99999", "/staff/awards/new", "/staff/awards/99999/edit");
    }

    private static async Task AreMissing(Browser browser, params string[] paths)
    {
        foreach (var path in paths)
        {
            var page = await browser.Try(path);
            Assert.True(page.Status == HttpStatusCode.NotFound, $"{path} → {(int)page.Status} {page.PathAndQuery}");
        }
    }

    [GeneratedRegex(@"\d+|=[^&]*")]
    private static partial Regex Numbers();
}
