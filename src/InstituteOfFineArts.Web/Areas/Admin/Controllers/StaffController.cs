using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Admin.AuditLog;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Admin.Staff;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin – staff accounts (M03, task BE2-02; screens SCR-11..13):
/// GET /admin/staff · GET/POST /admin/staff/new · GET /admin/staff/{id} · GET/POST /admin/staff/{id}/edit ·
/// POST /admin/staff/{id}/reset-password, /lock, /unlock, /delete.
/// </summary>
[Route("admin/staff")]
public class StaffController : AdminBaseController
{
    /// <summary>History of the account (audit log).</summary>
    private readonly IAuditLogService _audit;

    /// <summary>Staff service.</summary>
    private readonly IStaffService _staff;

    /// <summary>Receives the staff service through Dependency Injection.</summary>
    public StaffController(IStaffService staff, IAuditLogService audit)
    {
        _audit = audit;
        _staff = staff;
    }

    /// <summary>List with filters and paging.</summary>
    /// <param name="search">Filters from the query string</param>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] StaffSearchVm search)
    {
        ViewBag.Search = search;
        return View(await _staff.SearchAsync(search));
    }

    /// <summary>Empty create form (role STAFF, joined today).</summary>
    [HttpGet("new")]
    public IActionResult Create() => View(new CreateStaffVm { JoinedDate = Helpers.DateTimeHelper.Today });

    /// <summary>Creates the account + profile, then opens the details.</summary>
    /// <param name="form">Form data</param>
    [HttpPost("new")]
    public async Task<IActionResult> Create(CreateStaffVm form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await _staff.CreateAsync(form);
                TempData["Success"] = "Staff member created.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(ex.Field ?? string.Empty, ex.Message);
            }
        }
        // Typed values stay in the form (TC-M03-03); password inputs never render their value
        return View(form);
    }

    /// <summary>Details: login, personal and job information, related data.</summary>
    /// <param name="id">staff_profile.id</param>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, [FromQuery] string? tab, [FromQuery] int page = 1)
    {
        try
        {
            var details = await _staff.GetDetailsAsync(id, User.GetAccountId());
            await LoadHistoryAsync(id, tab, page);
            return View(details);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Edit form.</summary>
    /// <param name="id">staff_profile.id</param>
    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id)
    {
        try
        {
            return View(await _staff.GetForEditAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Saves changes (username never changes).</summary>
    /// <param name="id">staff_profile.id</param>
    /// <param name="form">Form data</param>
    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, StaffFormVm form)
    {
        try
        {
            if (ModelState.IsValid)
            {
                await _staff.UpdateAsync(id, form, User.GetAccountId());
                TempData["Success"] = "Staff member updated.";
                return RedirectToAction(nameof(Details), new { id });
            }
            form.Username = (await _staff.GetForEditAsync(id)).Username;
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field ?? string.Empty, ex.Message);
            form.Username = (await _staff.GetForEditAsync(id)).Username;
        }
        form.Id = id;
        return View(form);
    }

    /// <summary>Sets a temporary password.</summary>
    /// <param name="id">staff_profile.id</param>
    /// <param name="form">New password</param>
    [HttpPost("{id:long}/reset-password")]
    public Task<IActionResult> ResetPassword(long id, ResetPasswordVm form)
        => RunAsync(id, async () =>
        {
            if (!ModelState.IsValid)
            {
                throw new BusinessException(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
            }
            await _staff.ResetPasswordAsync(id, form.NewPassword);
            return "Password reset. Give the new password to the staff member.";
        });

    /// <summary>Locks the account.</summary>
    /// <param name="id">staff_profile.id</param>
    [HttpPost("{id:long}/lock")]
    public Task<IActionResult> Lock(long id)
        => RunAsync(id, async () =>
        {
            await _staff.SetActiveAsync(id, false, User.GetAccountId());
            return "Account locked." + await JuryWarningAsync(id);
        });

    /// <summary>Unlocks the account.</summary>
    /// <param name="id">staff_profile.id</param>
    [HttpPost("{id:long}/unlock")]
    public Task<IActionResult> Unlock(long id)
        => RunAsync(id, async () =>
        {
            await _staff.SetActiveAsync(id, true, User.GetAccountId());
            return "Account unlocked.";
        });

    /// <summary>Deletes the account, or locks it when related data exists (BR-04).</summary>
    /// <param name="id">staff_profile.id</param>
    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            var result = await _staff.DeleteAsync(id, User.GetAccountId());
            if (result == StaffDeleteResult.Deleted)
            {
                TempData["Success"] = "Staff member deleted.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Success"] = "This staff member has related data (competitions, evaluations…), so the account was locked instead of deleted."
                                  + await JuryWarningAsync(id);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// After locking: the juries still waiting for this person, who can no longer grade (review A2). Empty when none.
    /// </summary>
    private async Task<string> JuryWarningAsync(long id)
    {
        var juries = await _staff.OpenJuriesAsync(id);
        return juries.Count == 0
            ? string.Empty
            : $" They are still on the jury of {string.Join(", ", juries)}: remove them from the jury (their grades are kept) so the results can be published.";
    }

    /// <summary>Runs an action from the details page and returns to it with a success or error message.</summary>
    private async Task<IActionResult> RunAsync(long id, Func<Task<string>> action)
    {
        try
        {
            TempData["Success"] = await action();
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>
    /// History tab of the account page: "logins" (sign-ins, refused sign-ins, sign-outs – web and app), "activity"
    /// (what the account did) or "changes" (what was done to the account: edited, locked, password reset…).
    /// </summary>
    private async Task LoadHistoryAsync(long profileId, string? tab, int page)
    {
        tab = tab is "activity" or "changes" ? tab : "logins";
        ViewBag.Tab = tab;
        if (await _audit.AccountIdOfProfileAsync(student: false, profileId) is not { } accountId)
        {
            return;
        }
        var query = tab switch
        {
            "activity" => new AuditHistoryQuery { ActorAccountId = accountId, ExceptCategory = AuditCategory.LOGIN },
            "changes" => new AuditHistoryQuery { TargetAccountId = accountId, ExceptCategory = AuditCategory.LOGIN },
            _ => new AuditHistoryQuery { AccountId = accountId, Category = AuditCategory.LOGIN },
        };
        query.Page = page;
        var title = tab switch { "activity" => "Activity", "changes" => "Changes to this account", _ => "Login history" };
        ViewBag.History = new HistoryVm(await _audit.GetHistoryAsync(query), title, ShowObject: tab == "activity");
    }
}
