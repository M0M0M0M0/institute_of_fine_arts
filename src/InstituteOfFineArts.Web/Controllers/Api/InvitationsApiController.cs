using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Api;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Controllers.Api;

/// <summary>Mobile app – invitations to exhibitions (BR-51), staff and student sides; every rule is in IExhibitionInvitationService.</summary>
[Route("api")]
public class InvitationsApiController : ApiControllerBase
{
    private readonly IExhibitionInvitationService _invitations;

    /// <summary>Receives the invitation service through Dependency Injection.</summary>
    public InvitationsApiController(IExhibitionInvitationService invitations)
    {
        _invitations = invitations;
    }

    /// <summary>Body of POST /api/staff/exhibitions/{id}/invitations.</summary>
    public sealed class InviteRequest
    {
        public List<long>? SubmissionIds { get; set; }
        public string? Message { get; set; }
        public DateOnly? RespondBy { get; set; }
    }

    /// <summary>Body of POST /api/student/invitations/{id}/accept.</summary>
    public sealed class AcceptRequest
    {
        public decimal? AskingPrice { get; set; }

        /// <summary>Shown only, not for sale (BR-55): no asking price.</summary>
        public bool NotForSale { get; set; }
    }

    /// <summary>Body of POST /api/student/invitations/{id}/decline.</summary>
    public sealed class DeclineRequest
    {
        public string? Reason { get; set; }
    }

    /// <summary>GET: invitations of an exhibition.</summary>
    [HttpGet("staff/exhibitions/{id:long}/invitations")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> ForExhibition(long id) => Ok(await _invitations.GetForExhibitionAsync(id));

    /// <summary>GET: paintings that can be invited (?q=).</summary>
    [HttpGet("staff/exhibitions/{id:long}/invitation-candidates")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> Candidates(long id, [FromQuery] string? q) => Ok(await _invitations.GetCandidatesAsync(id, q));

    /// <summary>POST: invites; answers how many were invited.</summary>
    [HttpPost("staff/exhibitions/{id:long}/invitations")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> Invite(long id, InviteRequest request)
        => Ok(new
        {
            invited = await _invitations.InviteAsync(new InviteFormVm
            {
                ExhibitionId = id, SubmissionIds = request.SubmissionIds ?? [], Message = request.Message, RespondBy = request.RespondBy,
            }, User.GetProfileId()),
        });

    /// <summary>POST: takes an open invitation back.</summary>
    [HttpPost("staff/invitations/{id:long}/withdraw")]
    [Authorize(Roles = RoleNames.Staff)]
    public async Task<IActionResult> Withdraw(long id)
    {
        await _invitations.WithdrawAsync(id);
        return NoContent();
    }

    /// <summary>GET: the student's invitations, open ones first.</summary>
    [HttpGet("student/invitations")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Mine() => Ok(await _invitations.GetMineAsync(User.GetProfileId()));

    /// <summary>GET: one invitation of the student.</summary>
    [HttpGet("student/invitations/{id:long}")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Mine(long id) => Ok(await _invitations.GetMineAsync(id, User.GetProfileId()));

    /// <summary>POST: agrees; answers the id of the new exhibition entry.</summary>
    [HttpPost("student/invitations/{id:long}/accept")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Accept(long id, AcceptRequest request)
        => Ok(new { entryId = await _invitations.AcceptAsync(id, request.AskingPrice, User.GetProfileId(), User.GetAccountId(), request.NotForSale) });

    /// <summary>POST: refuses.</summary>
    [HttpPost("student/invitations/{id:long}/decline")]
    [Authorize(Roles = RoleNames.Student)]
    public async Task<IActionResult> Decline(long id, DeclineRequest request)
    {
        await _invitations.DeclineAsync(id, request.Reason, User.GetProfileId());
        return NoContent();
    }
}
