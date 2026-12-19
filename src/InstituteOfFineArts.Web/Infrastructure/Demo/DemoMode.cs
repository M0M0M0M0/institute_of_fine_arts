using Microsoft.Data.SqlClient;

namespace InstituteOfFineArts.Web.Infrastructure.Demo;

/// <summary>
/// Demo mode: started with the launch profile "demo" (<c>Demo:Enabled</c> = true) and only in Development; anywhere
/// else the setting is ignored. The site then uses its own database and upload folder, so a presentation or a
/// rehearsal never touches the normal data, adds the demo sample data (Data/Seed/DbSeeder.Demo.cs) and lets the
/// administrator move the clock to the next day (<see cref="DemoClock"/>).
/// </summary>
public static class DemoMode
{
    /// <summary>Configuration key that turns the demo mode on.</summary>
    public const string EnabledKey = "Demo:Enabled";

    /// <summary>Database of the demo, next to the normal one on the same server.</summary>
    public const string Database = "IFA_DEMO";

    /// <summary>Upload folder of the demo, relative to the content root.</summary>
    public const string UploadFolder = "uploads-demo";

    /// <summary>True when the demo mode is asked for and the environment is Development.</summary>
    public static bool IsOn(IConfiguration configuration, IHostEnvironment environment)
        => environment.IsDevelopment() && configuration.GetValue(EnabledKey, false);

    /// <summary>In demo mode, points the site to the demo database and upload folder.</summary>
    /// <param name="builder">The web application builder, after the connection string was added</param>
    public static void UseDemoMode(this WebApplicationBuilder builder)
    {
        if (!IsOn(builder.Configuration, builder.Environment)) return;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = DemoConnection(builder.Configuration.GetConnectionString("DefaultConnection")),
            ["Upload:RootPath"] = UploadFolder,
            // The sample accounts have made-up addresses: write the e-mails to the pickup folder instead of sending them
            ["Email:Host"] = "",
        });
    }

    /// <summary>The same connection with the demo database.</summary>
    public static string DemoConnection(string? connectionString)
        => new SqlConnectionStringBuilder(connectionString) { InitialCatalog = Database }.ConnectionString;
}
