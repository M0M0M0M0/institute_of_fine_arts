using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Data;

/// <summary>
/// Start of a real server (Docker, docs/plan/07): brings the database up to date and creates the first administrator, who
/// then creates every other account. Development uses Seed/DbSeeder instead, which adds sample data.
/// </summary>
public static class FirstRun
{
    /// <summary>User name of the first administrator.</summary>
    public const string AdminUsername = "admin";

    /// <summary>Shortest password accepted for the first administrator.</summary>
    public const int MinPasswordLength = 10;

    /// <summary>
    /// Applies pending migrations when <c>Setup:Migrate</c> is true, then creates the administrator with
    /// <c>Setup:AdminPassword</c> when there is no account at all. Without these settings nothing happens.
    /// </summary>
    public static async Task PrepareAsync(IServiceProvider services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("Setup:Migrate")) return;
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await CreateAdminAsync(db, configuration["Setup:AdminPassword"]);
    }

    /// <summary>Creates the first administrator; does nothing when the database already has an account.</summary>
    internal static async Task CreateAdminAsync(AppDbContext db, string? password)
    {
        if (await db.Accounts.AnyAsync()) return;
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
        {
            throw new InvalidOperationException(
                $"The database has no account yet. Set Setup:AdminPassword (at least {MinPasswordLength} characters) to create the first administrator \"{AdminUsername}\".");
        }
        db.StaffProfiles.Add(new StaffProfile
        {
            StaffCode = "NV0001", Position = "System Administrator", JoinedDate = DateTimeHelper.Today,
            Account = new Account
            {
                Username = AdminUsername, PasswordHash = BCrypt.Net.BCrypt.HashPassword(password), FullName = "Administrator",
                Email = "admin@ifa.local", Role = Role.ADMIN, Active = true,
            },
        });
        await db.SaveChangesAsync();
    }
}
