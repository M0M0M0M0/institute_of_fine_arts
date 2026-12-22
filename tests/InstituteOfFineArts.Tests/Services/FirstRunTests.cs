using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>First administrator of a real server (docs/plan/07).</summary>
public class FirstRunTests
{
    private static AppDbContext NewDb() => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task CreateAdmin_OnlyInAnEmptyDatabase()
    {
        await using var db = NewDb();
        await FirstRun.CreateAdminAsync(db, "A-long-password-1");
        var admin = await db.Accounts.SingleAsync();
        Assert.Equal((FirstRun.AdminUsername, Role.ADMIN, true), (admin.Username, admin.Role, admin.Active));
        Assert.True(BCrypt.Net.BCrypt.Verify("A-long-password-1", admin.PasswordHash));

        // Later starts change nothing, whatever the setting says
        await FirstRun.CreateAdminAsync(db, "Another-password-2");
        await FirstRun.CreateAdminAsync(db, null);
        Assert.Equal(admin.PasswordHash, (await db.Accounts.SingleAsync()).PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("short")]
    public async Task CreateAdmin_NoOrShortPassword_Refused(string? password)
    {
        await using var db = NewDb();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => FirstRun.CreateAdminAsync(db, password));
        Assert.Contains("Setup:AdminPassword", error.Message);
        Assert.False(await db.Accounts.AnyAsync());
    }
}
