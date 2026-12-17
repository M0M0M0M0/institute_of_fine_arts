using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Staff.Controllers;

/// <summary>
/// Staff – add paintings from the pool to an upcoming exhibition (BR-55): the students allowed it beforehand (shown
/// only, or for sale at their price), so the paintings are accepted at once, without an invitation.
/// GET/POST /staff/exhibitions/{exhibitionId}/pool.
/// </summary>
public class PoolController : StaffBaseController
{
    private readonly IExhibitionOfferService _offers;

    /// <summary>Receives the pool service through Dependency Injection.</summary>
    public PoolController(IExhibitionOfferService offers)
    {
        _offers = offers;
    }

    /// <summary>The pooled paintings that can go to the exhibition, with filters and pages.</summary>
    /// <param name="exhibitionId">Exhibition id</param>
    /// <param name="painting">Part of the painting's title</param>
    /// <param name="student">Part of the student's name or code</param>
    /// <param name="competitionId">Competition of the painting</param>
    /// <param name="page">Page of the list</param>
    [HttpGet("staff/exhibitions/{exhibitionId:long}/pool")]
    public async Task<IActionResult> Index(long exhibitionId, string? painting, string? student, long? competitionId, int page = 1)
    {
        try
        {
            return View(await _offers.GetPoolAsync(exhibitionId, new InvitationCandidateFilter(painting, student, competitionId), page));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
            return Redirect($"/staff/exhibitions/{exhibitionId}");
        }
    }

    /// <summary>Adds the chosen paintings, then back to the artworks of the exhibition.</summary>
    /// <param name="exhibitionId">Exhibition id</param>
    /// <param name="form">Chosen paintings and the filters of the page</param>
    [HttpPost("staff/exhibitions/{exhibitionId:long}/pool")]
    public async Task<IActionResult> Index(long exhibitionId, PoolFormVm form)
    {
        try
        {
            var count = await _offers.AddAsync(exhibitionId, form.SubmissionIds, User.GetProfileId(), User.GetAccountId());
            var left = form.SubmissionIds.Distinct().Count() - count;
            TempData["Success"] = (count == 1 ? "1 painting added to the exhibition." : $"{count} paintings added to the exhibition.")
                                  + (left > 0 ? $" {left} painting(s) could no longer be added." : "");
            return Redirect($"/staff/exhibition-entries?exhibitionId={exhibitionId}");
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
            return Redirect($"/staff/exhibitions/{exhibitionId}");
        }

        // Show the list again with what was ticked
        var current = await _offers.GetPoolAsync(exhibitionId, new InvitationCandidateFilter(form.Painting, form.Student, form.CompetitionId), form.Page);
        current.SubmissionIds = form.SubmissionIds;
        return View(current);
    }
}
