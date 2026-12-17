using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using InstituteOfFineArts.Web.ViewModels.Invitations;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// The exhibition pool (BR-55): each student says, for each painting, whether the staff may add it to exhibitions
/// without asking (shown only, or for sale at a price). The staff add pooled paintings directly; the others only by
/// invitation (BR-51).
/// </summary>
public interface IExhibitionOfferService
{
    /// <summary>The student's paintings that can go to exhibitions (graded, not disqualified, not sold), newest first.</summary>
    Task<PagedResult<MyOfferRowVm>> GetMineAsync(long studentProfileId, int page = 1);

    /// <summary>Saves what the student allows for one of their paintings.</summary>
    Task SaveAsync(OfferFormVm form, long studentProfileId);

    /// <summary>"Add from the pool" form of an upcoming exhibition: pooled paintings that can still go there, best score first.</summary>
    Task<PoolFormVm> GetPoolAsync(long exhibitionId, InvitationCandidateFilter? filter = null, int page = 1);

    /// <summary>
    /// Adds the chosen pooled paintings to the exhibition: ACCEPTED at once, at the student's price or shown only. Returns
    /// how many were added (paintings no longer possible are left out).
    /// </summary>
    Task<int> AddAsync(long exhibitionId, IReadOnlyCollection<long> submissionIds, long staffProfileId, long accountId);
}
