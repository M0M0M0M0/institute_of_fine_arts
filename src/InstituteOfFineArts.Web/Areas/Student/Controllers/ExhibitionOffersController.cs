using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Student.Controllers;

/// <summary>
/// Student – what the institute may do with each painting at exhibitions (BR-55): not offered (the staff must invite),
/// shown only, or for sale at a price. Offered paintings form the pool the staff add from without asking.
/// GET /student/exhibition-offers · POST /student/exhibition-offers/{submissionId}.
/// </summary>
[Route("student/exhibition-offers")]
public class ExhibitionOffersController : StudentBaseController
{
    private readonly IExhibitionOfferService _offers;

    /// <summary>Receives the pool service through Dependency Injection.</summary>
    public ExhibitionOffersController(IExhibitionOfferService offers)
    {
        _offers = offers;
    }

    /// <summary>The student's paintings that can go to exhibitions, with their current choice.</summary>
    /// <param name="page">Page of the list</param>
    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1) => View(await _offers.GetMineAsync(User.GetProfileId(), page));

    /// <summary>Saves the choice for one painting, then back to the same page of the list.</summary>
    /// <param name="submissionId">Painting</param>
    /// <param name="form">Choice and price</param>
    /// <param name="page">Page to come back to</param>
    [HttpPost("{submissionId:long}")]
    public async Task<IActionResult> Save(long submissionId, OfferFormVm form, int page = 1)
    {
        form.SubmissionId = submissionId;
        try
        {
            await _offers.SaveAsync(form, User.GetProfileId());
            TempData["Success"] = "Your choice has been saved.";
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
        catch (BusinessException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect($"/student/exhibition-offers?page={page}#painting-{submissionId}");
    }
}
