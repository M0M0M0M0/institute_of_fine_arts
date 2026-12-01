using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Admin.AuditLog;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Staff.Exhibitions;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Staff.Controllers;

/// <summary>
/// Staff – exhibition management (M09, task BE2-09; F-M09-01, F-M09-02, screen SCR-29):
/// GET /staff/exhibitions (list + search) · GET/POST /staff/exhibitions/new · GET /staff/exhibitions/{id}
/// GET/POST /staff/exhibitions/{id}/edit · POST /staff/exhibitions/{id}/delete.
/// The Teacher area shows the same exhibitions read only (/teacher/exhibitions) with the shared views.
/// </summary>
[Route("staff/exhibitions")]
public class ExhibitionsController : StaffBaseController
{
    /// <summary>Exhibition service.</summary>
    private readonly IExhibitionService _exhibitions;

    /// <summary>History of the exhibition (audit log).</summary>
    private readonly IAuditLogService _audit;

    /// <summary>Receives the exhibition service through Dependency Injection.</summary>
    public ExhibitionsController(IExhibitionService exhibitions, IAuditLogService audit)
    {
        _exhibitions = exhibitions;
        _audit = audit;
    }

    /// <summary>List with filters (name, city, status, date range) and paging.</summary>
    /// <param name="search">Filters from the query string</param>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] ExhibitionSearchVm search)
    {
        ViewBag.Search = search;
        return View(await _exhibitions.SearchAsync(search));
    }

    /// <summary>Empty create form.</summary>
    [HttpGet("new")]
    public IActionResult Create() => View(new ExhibitionFormVm());

    /// <summary>Creates the exhibition, then opens its details.</summary>
    /// <param name="form">Form data</param>
    [HttpPost("new")]
    public async Task<IActionResult> Create(ExhibitionFormVm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }
        try
        {
            var id = await _exhibitions.CreateAsync(form, User.GetProfileId());
            TempData["Success"] = "Exhibition created.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field ?? string.Empty, ex.Message);
            return View(form);
        }
    }

    /// <summary>Details: information, status and entry counts.</summary>
    /// <param name="id">Exhibition id</param>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, [FromServices] IExhibitionInvitationService invitations)
    {
        try
        {
            var details = await _exhibitions.GetDetailsAsync(id);
            ViewBag.Invitations = await invitations.GetForExhibitionAsync(id);
            ViewBag.History = new HistoryVm(
                await _audit.GetHistoryAsync(new AuditHistoryQuery { ExhibitionId = id, PageSize = 8 }),
                "History", $"/staff/exhibitions/{id}/history");
            return View(details);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Full history of the exhibition: edits, artworks proposed / accepted / rejected, sales and payments.</summary>
    /// <param name="id">Exhibition id</param>
    /// <param name="category">Kind of work (null = all)</param>
    /// <param name="user">Part of the user name</param>
    /// <param name="page">Page number</param>
    [HttpGet("{id:long}/history")]
    public async Task<IActionResult> History(long id, [FromQuery] AuditCategory? category, [FromQuery] string? user, [FromQuery] int page = 1)
    {
        try
        {
            var details = await _exhibitions.GetDetailsAsync(id);
            var rows = await _audit.GetHistoryAsync(new AuditHistoryQuery { ExhibitionId = id, Category = category, User = user, Page = page });
            return View("~/Views/Shared/HistoryPage.cshtml", new HistoryPageVm
            {
                Title = $"History of {details.Name}", BackUrl = $"/staff/exhibitions/{id}", BackText = details.Name,
                Category = category, User = user,
                Categories = [AuditCategory.EXHIBITION, AuditCategory.SALE],
                History = new HistoryVm(rows, "History"),
            });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Edit form with the current values.</summary>
    /// <param name="id">Exhibition id</param>
    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id)
    {
        try
        {
            return View(await _exhibitions.GetForEditAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Saves the changes (dates limited once artworks have been sent).</summary>
    /// <param name="id">Exhibition id</param>
    /// <param name="form">Form data</param>
    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, ExhibitionFormVm form)
    {
        try
        {
            if (ModelState.IsValid)
            {
                HttpContext.Items[AuditItems.Changes] = await _exhibitions.UpdateAsync(id, form);
                TempData["Success"] = "Exhibition updated.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError(ex.Field ?? string.Empty, ex.Message);
        }

        // Show the form again; the lock flags come from the database, not from the browser
        try
        {
            var current = await _exhibitions.GetForEditAsync(id);
            form.Id = id;
            form.HasEntries = current.HasEntries;
            form.DatesLocked = current.DatesLocked;
            return View(form);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Cancels an exhibition that has not started (review B14): reason required; its pending and accepted paintings are
    /// withdrawn and their students told. Recorded in the activity log with the reason.
    /// </summary>
    /// <param name="id">Exhibition id</param>
    /// <param name="reason">Why it is cancelled</param>
    [HttpPost("{id:long}/cancel")]
    public async Task<IActionResult> Cancel(long id, [FromForm] string? reason)
    {
        try
        {
            HttpContext.Items[AuditItems.Changes] = (await _exhibitions.CancelAsync(id, reason, User.GetProfileId())).ToList();
            TempData["Success"] = "The exhibition is cancelled. Its pending and accepted paintings were withdrawn and the students told.";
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

    /// <summary>Deletes an exhibition without entries (BR-42). POST only, with anti-forgery token.</summary>
    /// <param name="id">Exhibition id</param>
    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            await _exhibitions.DeleteAsync(id);
            TempData["Success"] = "Exhibition deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
