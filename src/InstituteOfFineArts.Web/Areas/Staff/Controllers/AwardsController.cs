using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Awards;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Staff.Controllers;

/// <summary>
/// Staff – awards given to submissions (F-M08-01..04, SCR-28, task BE1-11):
/// GET /staff/awards (list + search; winners come from the ranking when results are published, nothing is issued by hand)
/// GET/POST /staff/awards/{id}/edit · POST /staff/awards/{id}/delete (revoke with a reason, BR-33).
/// </summary>
[Route("staff/awards")]
public class AwardsController : StaffBaseController
{
    /// <summary>Issued award service.</summary>
    private readonly IAwardIssuedService _awards;

    /// <summary>Receives the issued award service through Dependency Injection.</summary>
    public AwardsController(IAwardIssuedService awards)
    {
        _awards = awards;
    }

    /// <summary>List with filters (competition, student, award, issued date range) and paging.</summary>
    /// <param name="search">Filters from the query string</param>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AwardIssuedSearchVm search)
    {
        ViewBag.Search = search;
        ViewBag.Competitions = await _awards.GetCompetitionOptionsAsync();
        try
        {
            return View(await _awards.SearchAsync(search));
        }
        catch (BusinessException ex)
        {
            // Invalid filter (e.g. From after To): show the message and an empty list
            TempData["Error"] = ex.Message;
            return View(new PagedResult<AwardIssuedListItemVm> { Page = 1, PageSize = 10 });
        }
    }

    /// <summary>Edit form with the current values.</summary>
    /// <param name="id">award_issued.id</param>
    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id)
    {
        try
        {
            return View(await _awards.GetForEditAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Saves the issued date and the remarks (BR-32), then opens the competition details.</summary>
    /// <param name="id">award_issued.id</param>
    /// <param name="form">Form data</param>
    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, AwardIssuedFormVm form)
    {
        form.Id = id;
        try
        {
            if (ModelState.IsValid)
            {
                var competitionId = await _awards.UpdateAsync(id, form);
                TempData["Success"] = "Award updated.";
                return RedirectToAction(nameof(CompetitionsController.Details), "Competitions", new { id = competitionId });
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

        // Show the form again with the display data from the database
        try
        {
            await _awards.FillDisplayAsync(form);
            return View(form);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Revokes the award once the results are published (reason required and logged, BR-33), or removes it before
    /// publishing. POST only, with anti-forgery token.
    /// </summary>
    /// <param name="id">award_issued.id</param>
    /// <param name="revoke">Reason typed on the edit page</param>
    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> Delete(long id, RevokeAwardVm revoke)
    {
        try
        {
            var competitionId = await _awards.RemoveAsync(id, revoke.Reason, User.GetProfileId());
            HttpContext.Items[AuditItems.Done] = true; // the service wrote the row, with the reason and the competition
            TempData["Success"] = "Award revoked.";
            return RedirectToAction(nameof(CompetitionsController.Details), "Competitions", new { id = competitionId });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            // Missing reason → back to the edit page with the message
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Edit), new { id });
        }
    }
}
