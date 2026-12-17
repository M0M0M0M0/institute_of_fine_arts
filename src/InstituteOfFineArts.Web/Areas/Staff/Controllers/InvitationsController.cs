using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Staff.Controllers;

/// <summary>
/// Staff – invite students to put paintings in an upcoming exhibition (BR-51):
/// GET/POST /staff/exhibitions/{exhibitionId}/invitations/new · POST /staff/invitations/{id}/withdraw.
/// The invitations are listed on the page of the exhibition.
/// </summary>
public class InvitationsController : StaffBaseController
{
    private readonly IExhibitionInvitationService _invitations;

    /// <summary>Receives the invitation service through Dependency Injection.</summary>
    public InvitationsController(IExhibitionInvitationService invitations)
    {
        _invitations = invitations;
    }

    /// <summary>Form with the paintings that can be invited.</summary>
    /// <param name="exhibitionId">Exhibition id</param>
    /// <param name="painting">Part of the painting's title</param>
    /// <param name="student">Part of the student's name or code</param>
    /// <param name="competitionId">Competition of the painting</param>
    /// <param name="page">Page of the list</param>
    [HttpGet("staff/exhibitions/{exhibitionId:long}/invitations/new")]
    public async Task<IActionResult> Create(long exhibitionId, string? painting, string? student, long? competitionId, int page = 1)
    {
        try
        {
            return View(await _invitations.GetNewFormAsync(exhibitionId, new InvitationCandidateFilter(painting, student, competitionId), page));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return Exhibition(exhibitionId);
        }
    }

    /// <summary>Sends the invitations, then back to the exhibition.</summary>
    /// <param name="exhibitionId">Exhibition id</param>
    /// <param name="form">Paintings, message, last day to answer</param>
    [HttpPost("staff/exhibitions/{exhibitionId:long}/invitations/new")]
    public async Task<IActionResult> Create(long exhibitionId, InviteFormVm form)
    {
        form.ExhibitionId = exhibitionId;
        try
        {
            if (ModelState.IsValid)
            {
                var count = await _invitations.InviteAsync(form, User.GetProfileId());
                var left = form.SubmissionIds.Distinct().Count() - count;
                TempData["Success"] = (count == 1 ? "1 invitation sent." : $"{count} invitations sent.")
                                      + (left > 0 ? $" {left} painting(s) could no longer be invited." : "");
                return Exhibition(exhibitionId);
            }
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex) when (ex.Field != null)
        {
            ModelState.AddModelError(ex.Field, ex.Message);
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return Exhibition(exhibitionId);
        }

        // Show the form again with the data of the database; what was typed and chosen stays
        try
        {
            var current = await _invitations.GetNewFormAsync(exhibitionId,
                new InvitationCandidateFilter(form.Painting, form.Student, form.CompetitionId), form.Page);
            form.ExhibitionName = current.ExhibitionName;
            form.StartDate = current.StartDate;
            form.EndDate = current.EndDate;
            form.Candidates = current.Candidates;
            form.Competitions = current.Competitions;
            return View(form);
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return Exhibition(exhibitionId);
        }
    }

    /// <summary>Takes an open invitation back.</summary>
    /// <param name="id">Invitation id</param>
    [HttpPost("staff/invitations/{id:long}/withdraw")]
    public async Task<IActionResult> Withdraw(long id, long exhibitionId)
    {
        try
        {
            exhibitionId = await _invitations.WithdrawAsync(id);
            TempData["Success"] = "The invitation has been withdrawn.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Exhibition(exhibitionId);
    }

    private RedirectResult Exhibition(long id) => Redirect($"/staff/exhibitions/{id}#invitations");
}
