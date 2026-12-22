using InstituteOfFineArts.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>
/// The whole web application on a free port with its own SQL Server, started once for all tests: a container that is
/// removed afterwards, a temporary folder for the pictures and e-mails, the sample data without the archive. The
/// developer's own database, pictures, mail account and Firebase key are never used.
/// </summary>
public sealed class Site : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Passwords of the sample accounts (Data/Seed/DbSeeder.Accounts.cs), by role.</summary>
    private static readonly Dictionary<string, string> Passwords = new()
    {
        ["admin"] = "Admin@123", ["staff"] = "Staff@123", ["teacher"] = "Teacher@123", ["student"] = "Student@123",
    };

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly Dictionary<string, Browser> _signedIn = [];

    /// <summary>Folder of the uploads and e-mails of this run.</summary>
    public string Folder { get; } = Directory.CreateTempSubdirectory("ifa-tests-").FullName;

    /// <summary>Address of the running site, e.g. http://127.0.0.1:51234.</summary>
    public Uri Address => ClientOptions.BaseAddress;

    /// <summary>Starts SQL Server, then the site (which creates and fills the database).</summary>
    public async Task InitializeAsync()
    {
        await _sql.StartAsync();
        UseKestrel(0);
        StartServer();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        foreach (var browser in _signedIn.Values) browser.Dispose();
        await DisposeAsync();
        await _sql.DisposeAsync();
        Directory.Delete(Folder, recursive: true);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // These settings win over appsettings, User Secrets and .env
        builder.UseSetting("ConnectionStrings:DefaultConnection", _sql.GetConnectionString().Replace("Database=master", "Database=IFA_TEST") + ";MultipleActiveResultSets=true");
        builder.UseSetting("Upload:RootPath", Path.Combine(Folder, "uploads"));
        builder.UseSetting("Email:Host", "");
        builder.UseSetting("Email:PickupDirectory", Path.Combine(Folder, "mail"));
        builder.UseSetting("Push:ServiceAccountPath", "");
        // Behind a proxy the visitor's address comes from X-Forwarded-For (as in docker-compose): every test visitor has their own
        builder.UseSetting("ForwardedHeaders_Enabled", "true");
        builder.UseSetting("Demo:Enabled", "false");
        builder.UseSetting("Seed:Archive", "false");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(new byte[64]));
    }

    /// <summary>A new visitor, not signed in.</summary>
    public Browser Guest() => new(Address);

    /// <summary>The browser of a sample account; signs in once per run (sign-ins are limited per minute).</summary>
    public async Task<Browser> As(string username)
    {
        if (!_signedIn.TryGetValue(username, out var browser))
        {
            browser = Guest();
            await browser.SignIn(username, Passwords[username.TrimEnd("0123456789".ToCharArray())]);
            _signedIn[username] = browser;
        }
        return browser;
    }

    /// <summary>The account signs in again the next time (after signing out).</summary>
    public void Forget(string username) => _signedIn.Remove(username);

    /// <summary>Reads or prepares data directly in the database.</summary>
    public async Task<T> Db<T>(Func<AppDbContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Moves every date of the competition, as if the days had passed.</summary>
    public Task<int> ShiftAsync(long id, int days) => Db(async db =>
    {
        var c = await db.Competitions.Include(x => x.Milestones).SingleAsync(x => x.Id == id);
        (c.StartDate, c.EndDate) = (c.StartDate.AddDays(days), c.EndDate.AddDays(days));
        foreach (var m in c.Milestones) m.Date = m.Date.AddDays(days);
        foreach (var s in await db.Submissions.Where(x => x.CompetitionId == id).ToListAsync()) s.SubmittedAt = s.SubmittedAt.AddDays(days);
        return await db.SaveChangesAsync();
    });
}

/// <summary>Tests that share one running site; they run one after the other.</summary>
[CollectionDefinition(Name)]
public sealed class SiteCollection : ICollectionFixture<Site>
{
    public const string Name = "site";
}
