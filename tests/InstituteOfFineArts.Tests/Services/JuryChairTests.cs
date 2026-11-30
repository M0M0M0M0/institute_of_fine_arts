using InstituteOfFineArts.Web.Areas.Staff.Controllers;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// The chair of the jury on the create and edit form (BR-25, TC-M05-16): the chair is one of the judges, a single judge is
/// the chair, two or more need one, and a chair off the jury is refused instead of being dropped or replaced silently.
/// </summary>
public class JuryChairTests : IDisposable
{
    private static readonly DateOnly Today = DateTimeHelper.Today;

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly StaffProfile _staff = Person("staff01", Role.STAFF, "NV0001");
    private readonly StaffProfile _a = Person("teacher01", Role.TEACHER, "NV0002");
    private readonly StaffProfile _b = Person("teacher02", Role.TEACHER, "NV0003");
    private readonly StaffProfile _c = Person("teacher03", Role.TEACHER, "NV0004");

    public JuryChairTests()
    {
        _db.StaffProfiles.AddRange(_staff, _a, _b, _c);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static StaffProfile Person(string user, Role role, string code) => new()
    {
        StaffCode = code, JoinedDate = new DateOnly(2024, 1, 1),
        Account = new Account { Username = user, FullName = user, Email = user + "@ifa.local", Role = role, PasswordHash = "x" },
    };

    private CompetitionService Service => new(_db, new Mock<IFileStorageService>().Object, NullLogger<CompetitionService>.Instance, new Mock<INotificationService>().Object);

    private static CompetitionFormVm Form(long[] judges, long? chair) => new CompetitionFormVm
    {
        Title = "Autumn", StartDate = Today.AddDays(3), EndDate = Today.AddDays(10), JudgeIds = [.. judges], ChairId = chair,
    }.WithSchedule();

    /// <summary>The teachers by number: 1–3 = the three teachers, 99 = nobody.</summary>
    private long Id(int n) => n switch { 1 => _a.Id, 2 => _b.Id, 3 => _c.Id, _ => n * 1000L };

    private long[] Ids(string judges) => judges.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => Id(int.Parse(x))).ToArray();

    /// <summary>The stored jury, e.g. "1*,2" (* = chair).</summary>
    private async Task<string> JuryAsync(long competitionId)
        => string.Join(",", (await _db.CompetitionJudges.AsNoTracking().Where(j => j.CompetitionId == competitionId).ToListAsync())
            .Select(j => (N: j.JudgeId == _a.Id ? 1 : j.JudgeId == _b.Id ? 2 : 3, j.IsChair)).OrderBy(x => x.N).Select(x => x.N + (x.IsChair ? "*" : "")));

    /// <summary>#1, #3, #4, #6: saved as chosen; a single judge is the chair.</summary>
    [Theory]
    [InlineData("", null, "")]
    [InlineData("1", null, "1*")]
    [InlineData("1", 1, "1*")]
    [InlineData("1,2", 2, "1,2*")]
    public async Task Create_Saved(string judges, int? chair, string stored)
    {
        var id = await Service.CreateAsync(Form(Ids(judges), chair is { } n ? Id(n) : null), _staff.Id);
        Assert.Equal(stored, await JuryAsync(id));
    }

    /// <summary>#2, #5, #7, #9: a chair who is not on the jury (or does not exist) is refused and nothing is saved.</summary>
    [Theory]
    [InlineData("", 1)]
    [InlineData("1", 2)]
    [InlineData("1,2", 3)]
    [InlineData("1,2", 99)]
    [InlineData("1", 0)]
    [InlineData("1", -1)]
    public async Task Create_ChairOffTheJury_Refused(string judges, int chair)
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.CreateAsync(Form(Ids(judges), Id(chair)), _staff.Id));
        Assert.Equal((CompetitionService.ChairNotOnJuryMessage, nameof(CompetitionFormVm.ChairId)), (ex.Message, ex.Field));
        Assert.Empty(_db.Competitions);
    }

    /// <summary>#8: two or more judges need a chair; nothing is saved.</summary>
    [Theory]
    [InlineData("1,2")]
    [InlineData("1,2,3")]
    public async Task Create_NoChair_Refused(string judges)
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.CreateAsync(Form(Ids(judges), null), _staff.Id));
        Assert.Equal((CompetitionService.ChairRequiredMessage, nameof(CompetitionFormVm.ChairId)), (ex.Message, ex.Field));
        Assert.Empty(_db.Competitions);
    }

    /// <summary>#13: the chair is unticked and two are left without a new chair → refused, the stored jury stays.</summary>
    [Fact]
    public async Task Edit_ChairRemoved_TwoLeft_Refused()
    {
        var id = await SavedAsync("1,2,3", 1);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.UpdateAsync(id, Form(Ids("2,3"), null)));
        Assert.Equal((CompetitionService.ChairRequiredMessage, nameof(CompetitionFormVm.ChairId)), (ex.Message, ex.Field));
        Assert.Equal("1*,2,3", await JuryAsync(id));
    }

    /// <summary>An older competition whose jury was saved without a chair: the next edit has to choose one.</summary>
    [Fact]
    public async Task Edit_OlderJuryWithoutChair_MustChoose()
    {
        var id = await SavedAsync();
        (await _db.CompetitionJudges.SingleAsync(j => j.IsChair)).IsChair = false;
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var form = (await Service.GetForEditAsync(id)).WithSchedule();
        Assert.Null(form.ChairId);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.UpdateAsync(id, form));
        Assert.Equal(CompetitionService.ChairRequiredMessage, ex.Message);

        _db.ChangeTracker.Clear();
        form.ChairId = _b.Id;
        Assert.Contains("Chair of the jury: teacher02", await Service.UpdateAsync(id, form));
        Assert.Equal("1,2*", await JuryAsync(id));
    }

    /// <summary>#10: a new member who is not an active teacher is still refused with its own message.</summary>
    [Fact]
    public async Task Create_NotTeacher_Refused()
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.CreateAsync(Form([_staff.Id], _staff.Id), _staff.Id));
        Assert.Equal((CompetitionService.NotTeacherMessage, nameof(CompetitionFormVm.JudgeIds)), (ex.Message, ex.Field));
    }

    /// <summary>A saved competition with the jury 1* (chair), 2 – read again like a new request.</summary>
    private async Task<long> SavedAsync(string judges = "1,2", int chair = 1)
    {
        var id = await Service.CreateAsync(Form(Ids(judges), Id(chair)), _staff.Id);
        _db.ChangeTracker.Clear();
        return id;
    }

    /// <summary>#2, #5, #7, #9, #11 on the edit form: refused, the stored jury stays.</summary>
    [Theory]
    [InlineData("", 1)]
    [InlineData("2", 1)]
    [InlineData("2,3", 1)]
    [InlineData("1,2", 3)]
    [InlineData("1,2", 99)]
    public async Task Edit_ChairOffTheJury_Refused(string judges, int chair)
    {
        var id = await SavedAsync();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.UpdateAsync(id, Form(Ids(judges), Id(chair))));
        Assert.Equal((CompetitionService.ChairNotOnJuryMessage, nameof(CompetitionFormVm.ChairId)), (ex.Message, ex.Field));
        Assert.Equal("1*,2", await JuryAsync(id));
    }

    /// <summary>#1, #3, #12, #14: no jury; the chair removed and one judge left → that one is the chair; another chair is logged.</summary>
    [Theory]
    [InlineData("", null, "")]
    [InlineData("2", null, "2*")]
    [InlineData("1,2", 2, "1,2*")]
    [InlineData("2,3", 3, "2,3*")]
    public async Task Edit_Saved(string judges, int? chair, string stored)
    {
        var id = await SavedAsync();
        var changes = await Service.UpdateAsync(id, Form(Ids(judges), chair is { } n ? Id(n) : null));
        Assert.Equal(stored, await JuryAsync(id));
        if (judges == "1,2")
        {
            Assert.Contains("Chair of the jury: teacher02", changes);
        }
    }

    /// <summary>#15: a member locked after joining does not block the form, as a judge or as the chair; a locked newcomer does.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Edit_LockedMember_StillSaved(int chair)
    {
        var id = await SavedAsync();
        (await _db.Accounts.SingleAsync(a => a.Id == _a.AccountId)).Active = false;
        (await _db.Accounts.SingleAsync(a => a.Id == _c.AccountId)).Active = false;
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var form = await Service.GetForEditAsync(id);
        Assert.Contains(form.JudgeOptions, o => o.StaffId == _a.Id);      // still listed, so it can be seen and removed
        Assert.DoesNotContain(form.JudgeOptions, o => o.StaffId == _c.Id);

        await Service.UpdateAsync(id, Form(Ids("1,2"), Id(chair)));
        Assert.Equal(chair == 1 ? "1*,2" : "1,2*", await JuryAsync(id));

        _db.ChangeTracker.Clear();
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.UpdateAsync(id, Form(Ids("1,2,3"), Id(1))));
        Assert.Equal(CompetitionService.NotTeacherMessage, ex.Message);
    }

    private CompetitionsController Controller() => new(Service, new Mock<IAuditLogService>().Object, new Mock<ICompetitionResultService>().Object)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
            {
                User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                    [new System.Security.Claims.Claim(InstituteOfFineArts.Web.Infrastructure.Security.ClaimsPrincipalExtensions.ProfileIdClaim, _staff.Id.ToString())], "test")),
            },
        },
    };

    /// <summary>BR-26: criteria without a percentage come back with equal shares to confirm; nothing is saved yet.</summary>
    [Fact]
    public async Task Controller_BlankWeights_SharedAndConfirmed()
    {
        _db.GradingCriteria.AddRange(new GradingCriterion { Name = "A" }, new GradingCriterion { Name = "B" }, new GradingCriterion { Name = "C" });
        _db.SaveChanges();
        var form = Form(Ids("1"), null);
        form.Criteria = _db.GradingCriteria.Select(g => new CompetitionCriterionRowVm { CriterionId = g.Id }).ToList();
        var controller = Controller();

        var view = Assert.IsType<ViewResult>(await controller.Create(form));
        Assert.Equal([33.34m, 33.33m, 33.33m], Assert.IsType<CompetitionFormVm>(view.Model).Criteria.Select(c => c.Weight));
        Assert.Equal(CriterionWeights.SharedNotice, (string)controller.ViewBag.WeightsNotice);
        Assert.Empty(_db.Competitions);

        // Saved again as shown = confirmed
        await Service.CreateAsync(form, _staff.Id);
        Assert.Equal(100m, _db.CompetitionCriteria.Sum(c => c.WeightPercent));
    }

    /// <summary>BR-26: the weights entered already use the whole 100 % → refused on the empty row, with what to do.</summary>
    [Fact]
    public async Task Create_NothingLeftToShare_Refused()
    {
        _db.GradingCriteria.AddRange(new GradingCriterion { Name = "A" }, new GradingCriterion { Name = "B" });
        _db.SaveChanges();
        var form = Form(Ids("1"), null);
        form.Criteria = _db.GradingCriteria.Select(g => new CompetitionCriterionRowVm { CriterionId = g.Id }).ToList();
        form.Criteria[0].Weight = 100m;

        var controller = Controller();
        Assert.IsType<ViewResult>(await controller.Create(form));
        Assert.Equal(CompetitionService.NoWeightLeftMessage, controller.ModelState["Criteria[1].Weight"]!.Errors.Single().ErrorMessage);
        Assert.Null(form.Criteria[1].Weight);
        Assert.Empty(_db.Competitions);
    }

    /// <summary>#9, #21: a chair id that is not a number is refused with the same message, and the form comes back as it was filled in.</summary>
    [Fact]
    public async Task Controller_ChairNotANumber_SameMessage_FormKept()
    {
        var controller = Controller();
        controller.ModelState.AddModelError(nameof(CompetitionFormVm.ChairId), "The value 'abc' is not valid for ChairId.");

        var view = Assert.IsType<ViewResult>(await controller.Create(Form(Ids("1,2"), null)));
        Assert.Equal(CompetitionService.ChairNotOnJuryMessage, controller.ModelState[nameof(CompetitionFormVm.ChairId)]!.Errors.Single().ErrorMessage);
        Assert.Equal(Ids("1,2"), Assert.IsType<CompetitionFormVm>(view.Model).JudgeIds);
        Assert.Empty(_db.Competitions);
    }

    /// <summary>#21: another error brings the ticks and the chair back unchanged.</summary>
    [Fact]
    public async Task Controller_OtherError_KeepsTicksAndChair()
    {
        var controller = Controller();
        var form = Form(Ids("1,2"), Id(2));
        form.ResultsDate = form.GradingEndDate;

        var model = Assert.IsType<CompetitionFormVm>(Assert.IsType<ViewResult>(await controller.Create(form)).Model);
        Assert.Equal(Ids("1,2"), model.JudgeIds);
        Assert.Equal(Id(2), model.ChairId);
        Assert.Equal(3, model.JudgeOptions.Count);
    }
}
