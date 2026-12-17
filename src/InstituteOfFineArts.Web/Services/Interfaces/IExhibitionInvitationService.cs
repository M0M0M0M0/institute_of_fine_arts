using InstituteOfFineArts.Web.ViewModels.Invitations;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Invitations to put a painting in an upcoming exhibition (BR-51). Rule violations throw BusinessException, unknown ids
/// (for a student: also other students' invitations) NotFoundException.
/// </summary>
public interface IExhibitionInvitationService
{
    /// <summary>Form of an upcoming exhibition with the paintings that can be invited.</summary>
    /// <param name="exhibitionId">Exhibition</param>
    /// <param name="filter">Painting title, student name or code, competition (all optional)</param>
    /// <param name="page">Page of the list of paintings (1-based)</param>
    Task<InviteFormVm> GetNewFormAsync(long exhibitionId, InvitationCandidateFilter? filter = null, int page = 1);

    /// <summary>Paintings that can be invited, highest jury score first.</summary>
    /// <param name="exhibitionId">Upcoming exhibition</param>
    /// <param name="q">Part of the title, student or competition</param>
    Task<IReadOnlyList<InvitationCandidateVm>> GetCandidatesAsync(long exhibitionId, string? q);

    /// <summary>Invites the student of each chosen painting; returns how many were invited (paintings no longer possible are left out).</summary>
    /// <param name="form">Paintings, message, last day to answer</param>
    /// <param name="staffProfileId">Inviting staff member</param>
    Task<int> InviteAsync(InviteFormVm form, long staffProfileId);

    /// <summary>Invitations of an exhibition, newest first.</summary>
    Task<IReadOnlyList<InvitationVm>> GetForExhibitionAsync(long exhibitionId);

    /// <summary>Takes an open invitation back; the student is told.</summary>
    /// <returns>The exhibition</returns>
    Task<long> WithdrawAsync(long id);

    /// <summary>A student's invitations: open ones first (soonest answer), then the others, newest first.</summary>
    Task<IReadOnlyList<InvitationVm>> GetMineAsync(long studentProfileId);

    /// <summary>One invitation of the student.</summary>
    Task<InvitationVm> GetMineAsync(long id, long studentProfileId);

    /// <summary>
    /// The student agrees: the painting is accepted in the exhibition at this price, or shown only when
    /// <paramref name="notForSale"/> (BR-55). Returns the new entry.
    /// </summary>
    Task<long> AcceptAsync(long id, decimal? askingPrice, long studentProfileId, long accountId, bool notForSale = false);

    /// <summary>The student refuses, with an optional reason.</summary>
    Task DeclineAsync(long id, string? reason, long studentProfileId);
}
