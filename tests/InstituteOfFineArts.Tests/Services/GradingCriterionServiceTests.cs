using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.ViewModels.Admin.Grading;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>The grading library of the administrator: criteria (unique name, hidden instead of deleted when used) and rating thresholds.</summary>
public class GradingCriterionServiceTests : IDisposable
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private GradingCriterionService Service => new(_db);

    public void Dispose() => _db.Dispose();

    private async Task<long> AddAsync(string name, bool used = false)
    {
        var criterion = new GradingCriterion { Name = name, Active = true };
        _db.GradingCriteria.Add(criterion);
        await _db.SaveChangesAsync();
        if (used)
        {
            _db.CompetitionCriteria.Add(new CompetitionCriterion { CompetitionId = 1, CriterionId = criterion.Id, WeightPercent = 100 });
            await _db.SaveChangesAsync();
        }
        return criterion.Id;
    }

    /// <summary>A new criterion is stored without spaces around it; an empty description is no description.</summary>
    [Fact]
    public async Task Save_New_Trimmed()
    {
        var id = await Service.SaveAsync(new CriterionFormVm { Name = "  Colour ", Description = "  ", Active = true });

        var form = await Service.GetForEditAsync(id);
        Assert.Equal("Colour", form.Name);
        Assert.Null(form.Description);
        Assert.True(form.Active);
    }

    /// <summary>A missing name or one already used (upper/lower case does not matter) is refused at the name field.</summary>
    [Theory]
    [InlineData(null, GradingCriterionService.NameRequiredMessage)]
    [InlineData("   ", GradingCriterionService.NameRequiredMessage)]
    [InlineData("TECHNIQUE", GradingCriterionService.DuplicateNameMessage)]
    public async Task Save_WrongName_Refused(string? name, string message)
    {
        await AddAsync("Technique");

        var error = await Assert.ThrowsAsync<BusinessException>(() => Service.SaveAsync(new CriterionFormVm { Name = name! }));

        Assert.Equal(message, error.Message);
        Assert.Equal(nameof(CriterionFormVm.Name), error.Field);
        Assert.Equal(1, await _db.GradingCriteria.CountAsync());
    }

    /// <summary>An existing criterion can keep its own name while the rest changes.</summary>
    [Fact]
    public async Task Save_Existing_Changed()
    {
        var id = await AddAsync("Technique");

        await Service.SaveAsync(new CriterionFormVm { Id = id, Name = "technique", Description = "Skill of the hand", Active = false });

        var stored = await _db.GradingCriteria.SingleAsync();
        Assert.Equal(("technique", "Skill of the hand", false), (stored.Name, stored.Description, stored.Active));
    }

    /// <summary>A criterion that does not exist cannot be opened, changed or deleted.</summary>
    [Fact]
    public async Task Unknown_NotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => Service.GetForEditAsync(99));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.SaveAsync(new CriterionFormVm { Id = 99, Name = "Any" }));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.DeleteOrHideAsync(99));
    }

    /// <summary>One used by a competition is only hidden (the score sheets keep its name); an unused one is deleted.</summary>
    [Fact]
    public async Task DeleteOrHide()
    {
        var used = await AddAsync("Creativity", used: true);
        var unused = await AddAsync("Mood");

        Assert.False(await Service.DeleteOrHideAsync(used));
        Assert.True(await Service.DeleteOrHideAsync(unused));

        var left = await _db.GradingCriteria.SingleAsync();
        Assert.Equal((used, false), (left.Id, left.Active));
    }

    /// <summary>The library: active criteria first, then by name, with the number of competitions using each.</summary>
    [Fact]
    public async Task Library_OrderAndUsage()
    {
        await AddAsync("Technique", used: true);
        await AddAsync("Colour");
        var hidden = await AddAsync("Anatomy", used: true);
        await Service.DeleteOrHideAsync(hidden);

        var library = await Service.GetLibraryAsync();

        Assert.Equal(["Colour", "Technique", "Anatomy"], library.Criteria.Select(c => c.Name));
        Assert.Equal([0, 1, 1], library.Criteria.Select(c => c.UsedBy));
    }

    /// <summary>Thresholds are saved the first time and changed the next; only real changes are written to the history.</summary>
    [Fact]
    public async Task Thresholds_SavedAndChanged()
    {
        await Service.SaveThresholdsAsync(new ThresholdsFormVm { Best = 90, Better = 75, Good = 60, Moderate = 40 });

        var changes = await Service.SaveThresholdsAsync(new ThresholdsFormVm { Best = 92.5m, Better = 75, Good = 60, Moderate = 40 });

        Assert.Equal(["BEST: 90 → 92.5"], changes);
        Assert.Equal(92.5m, (await Service.GetLibraryAsync()).Thresholds.Best);
        Assert.Equal(4, await _db.RatingThresholds.CountAsync());
    }

    /// <summary>A missing value, one outside 0–100 or one not lower than the rating above is refused.</summary>
    [Theory]
    [InlineData(null, 75, 60, 40)]
    [InlineData(101, 75, 60, 40)]
    [InlineData(90, 90, 60, 40)]
    [InlineData(90, 75, 60, -1)]
    [InlineData(90, 75, 40, 60)]
    public async Task Thresholds_Wrong_Refused(int? best, int? better, int? good, int? moderate)
    {
        await Assert.ThrowsAsync<BusinessException>(() => Service.SaveThresholdsAsync(new ThresholdsFormVm { Best = best, Better = better, Good = good, Moderate = moderate }));
        Assert.Empty(_db.RatingThresholds);
    }
}
