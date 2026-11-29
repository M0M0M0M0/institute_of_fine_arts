using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Admin.Results;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Admin.Controllers;

/// <summary>
/// Administrator – correcting published results (review A7, decided 29/11/2026):
/// GET /admin/results (published competitions), GET /admin/results/{id} (their entries),
/// POST /admin/results/{id}/reopen (back to CLOSED so the jury can regrade, reason required),
/// POST /admin/results/entries/{submissionId}/disqualify (disqualify after publishing, reason required).
/// Every POST is written to the activity log with the reason.
/// </summary>
[Route("admin/results")]
public class ResultsController : AdminBaseController
{
    /// <summary>Correction service.</summary>
    private readonly IResultCorrectionService _corrections;

    /// <summary>Receives the service through Dependency Injection.</summary>
    public ResultsController(IResultCorrectionService corrections)
    {
        _corrections = corrections;
    }

    /// <summary>Published competitions, newest first.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _corrections.GetPublishedAsync());

    /// <summary>A published competition with its entries.</summary>
    /// <param name="id">competition.id</param>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id)
    {
        try
        {
            return View(await _corrections.GetResultsAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Reopens the results (GRADED → CLOSED).</summary>
    /// <param name="id">competition.id</param>
    /// <param name="form">Reason</param>
    [HttpPost("{id:long}/reopen")]
    public async Task<IActionResult> Reopen(long id, CorrectionReasonVm form)
    {
        try
        {
            HttpContext.Items[AuditItems.Changes] = (await _corrections.ReopenAsync(id, form.Reason, User.GetProfileId())).ToList();
            TempData["Success"] = "The results are reopened: the jury can change the grades, then staff publish again.";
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

    /// <summary>Disqualifies an entry after publishing.</summary>
    /// <param name="submissionId">Entry</param>
    /// <param name="competitionId">Its competition (to come back to the list)</param>
    /// <param name="form">Reason</param>
    [HttpPost("entries/{submissionId:long}/disqualify")]
    public async Task<IActionResult> Disqualify(long submissionId, [FromForm] long competitionId, CorrectionReasonVm form)
    {
        try
        {
            HttpContext.Items[AuditItems.Changes] = (await _corrections.DisqualifyAsync(submissionId, form.Reason, User.GetProfileId())).ToList();
            TempData["Success"] = "The entry is disqualified: its award is revoked and it no longer appears on the public pages.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id = competitionId });
    }
}
