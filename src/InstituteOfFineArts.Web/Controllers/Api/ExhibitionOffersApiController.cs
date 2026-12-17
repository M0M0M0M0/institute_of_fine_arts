using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Api;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Controllers.Api;

/// <summary>
/// The exhibition pool for the app (BR-55): the student's choice per painting, and the staff adding pooled paintings.
/// GET/PUT /api/student/exhibition-offers · GET/POST /api/staff/exhibitions/{id}/pool.
/// </summary>
[Route("api")]
public class ExhibitionOffersApiController : ApiControllerBase
{
    private readonly IExhibitionOfferService _offers;

    /// <summary>Receives the pool service through Dependency Injection.</summary>
    public ExhibitionOffersApiController(IExhibitionOfferService offers)
    {
        _offers = offers;
    }

    /// <summary>Body of PUT /api/student/exhibition-offers/{submissionId}.</summary>
    public sealed class OfferRequest
    {
        /// <summary>NONE, DISPLAY or SALE.</summary>
        public ExhibitionOffer Offer { get; set; }

        /// <summary>Asking price when SALE.</summary>
        public decimal? OfferPrice { get; set; }
    }

    /// <summary>Body of POST /api/staff/exhibitions/{id}/pool.</summary>
    public sealed class AddRequest
    {
        public List<long> SubmissionIds { get; set; } = [];
    }

    /// <summary>GET: one page (20) of the student's paintings that can go to exhibitions, with their choice.</summary>
    [HttpGet("student/exhibition-offers")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Mine([FromQuery] int page = 1) => Ok(await _offers.GetMineAsync(User.GetProfileId(), page));

    /// <summary>PUT: saves the choice for one painting; answers the painting with its new choice.</summary>
    [HttpPut("student/exhibition-offers/{submissionId:long}")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Save(long submissionId, OfferRequest request)
    {
        await _offers.SaveAsync(new OfferFormVm { SubmissionId = submissionId, Offer = request.Offer, OfferPrice = request.OfferPrice },
            User.GetProfileId());
        return NoContent();
    }

    /// <summary>GET: one page (20) of the pool for an upcoming exhibition, with filters, highest score first.</summary>
    [HttpGet("staff/exhibitions/{id:long}/pool")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> Pool(long id, [FromQuery] string? painting, [FromQuery] string? student,
        [FromQuery] long? competitionId, [FromQuery] string? q, [FromQuery] int page = 1)
    {
        var form = await _offers.GetPoolAsync(id, new InvitationCandidateFilter(painting, student, competitionId, q), page);
        return Ok(new { form.Candidates.Items, form.Candidates.Page, form.Candidates.TotalPages, form.Candidates.TotalCount, form.Competitions });
    }

    /// <summary>POST: adds the chosen pooled paintings (ACCEPTED at once); answers how many were added.</summary>
    [HttpPost("staff/exhibitions/{id:long}/pool")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> Add(long id, AddRequest request)
        => Ok(new { added = await _offers.AddAsync(id, request.SubmissionIds, User.GetProfileId(), User.GetAccountId()) });
}
