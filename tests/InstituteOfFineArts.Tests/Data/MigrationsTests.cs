using InstituteOfFineArts.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Data;

/// <summary>The migrations describe the current model: a change of an entity always comes with its migration.</summary>
public class MigrationsTests
{
    /// <summary>No change of the model is missing from the migrations (checked offline, no database needed).</summary>
    [Fact]
    public void Migrations_MatchTheModel()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=none;Database=none").UseSnakeCaseNamingConvention().Options;
        using var db = new AppDbContext(options);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
