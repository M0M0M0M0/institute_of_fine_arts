using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Student.Controllers;

/// <summary>
/// Student – invitations to put a painting in an exhibition (BR-51): GET /student/invitations/{id} ·
/// POST /student/invitations/{id}/accept | decline. Open invitations are listed on /student/exhibition-entries.
/// Other students' invitations return 404.
/// </summary>
[Route("student/invitations")]
public class InvitationsController : StudentBaseController
{
    private readonly IExhibitionInvitationService _invitations;

    /// <summary>Receives the invitation service through Dependency Injection.</summary>
    public InvitationsController(IExhibitionInvitationService invitations)
    {
        _invitations = invitations;
    }

    /// <summary>The invitation, with the forms to answer while it is open.</summary>
    /// <param name="id">Invitation id</param>
    [HttpGet("{id:long}")]
    public Task<IActionResult> Details(long id) => ShowAsync(id);

    /// <summary>Agrees at the given price, then opens the new exhibition entry.</summary>
    /// <param name="id">Invitation id</param>
    /// <param name="form">Asking price</param>
    [HttpPost("{id:long}/accept")]
    public async Task<IActionResult> Accept(long id, AcceptInvitationVm form)
    {
        try
        {
            if (ModelState.IsValid)
            {
                var entryId = await _invitations.AcceptAsync(id, form.AskingPrice, User.GetProfileId(), User.GetAccountId(), form.NotForSale);
                TempData["Success"] = "Thank you! Your painting is now in the exhibition.";
                return RedirectToAction("Details", "ExhibitionEntries", new { id = entryId });
            }
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex) when (!string.IsNullOrEmpty(ex.Field))
        {
            ModelState.AddModelError(ex.Field, ex.Message);
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        ViewBag.AskingPrice = form.AskingPrice;
        return await ShowAsync(id);
    }

    /// <summary>Refuses.</summary>
    /// <param name="id">Invitation id</param>
    /// <param name="reason">Optional reason</param>
    [HttpPost("{id:long}/decline")]
    public async Task<IActionResult> Decline(long id, string? reason)
    {
        try
        {
            await _invitations.DeclineAsync(id, reason, User.GetProfileId());
            TempData["Success"] = "You declined the invitation.";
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

    private async Task<IActionResult> ShowAsync(long id)
    {
        try
        {
            return View(nameof(Details), await _invitations.GetMineAsync(id, User.GetProfileId()));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
