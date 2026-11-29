using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Admin.Controllers;

/// <summary>
/// Administrator – voiding a recorded sale (review B14, decided 29/11/2026): a sale entered by mistake or a painting the
/// buyer gave back. GET /admin/sales lists the sales not paid to the student yet; POST /admin/sales/{entryId}/void voids
/// one (reason required; SOLD → ACCEPTED or UNSOLD; the student is told). A sale already paid to the student cannot be
/// voided. Every POST is written to the activity log with the reason.
/// </summary>
[Route("admin/sales")]
public class SalesController : AdminBaseController
{
    /// <summary>Exhibition entry service.</summary>
    private readonly IExhibitionEntryService _entries;

    /// <summary>Receives the service through Dependency Injection.</summary>
    public SalesController(IExhibitionEntryService entries)
    {
        _entries = entries;
    }

    /// <summary>Sales that can still be voided, newest first.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(await _entries.GetVoidableSalesAsync());

    /// <summary>Voids one sale.</summary>
    /// <param name="entryId">exhibition_entry.id</param>
    /// <param name="reason">Why (required)</param>
    [HttpPost("{entryId:long}/void")]
    public async Task<IActionResult> Void(long entryId, [FromForm] string? reason)
    {
        try
        {
            HttpContext.Items[AuditItems.Changes] = (await _entries.VoidSaleAsync(entryId, reason, User.GetProfileId())).ToList();
            TempData["Success"] = "The sale is voided and the student told. Staff can record the right sale again from the entry page.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
