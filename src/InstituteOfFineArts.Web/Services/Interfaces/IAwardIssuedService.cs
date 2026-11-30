using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Awards;
using InstituteOfFineArts.Web.ViewModels.Staff.Submissions;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Awards given to submissions, managed by staff (F-M08-02..04, task BE1-11): edit, revoke, search (given by the ranking, BR-30).
/// Business rule violations throw BusinessException (with the form field when there is one);
/// unknown ids in the URL throw NotFoundException.
/// </summary>
public interface IAwardIssuedService
{
    /// <summary>Searches issued awards by competition, student, award name and issued date range, newest first.</summary>
    /// <param name="search">Filters and page</param>
    /// <param name="pageSize">Rows per page</param>
    Task<PagedResult<AwardIssuedListItemVm>> SearchAsync(AwardIssuedSearchVm search, int pageSize = 10);

    /// <summary>Competitions for the list filter: every CLOSED or GRADED competition, newest first.</summary>
    Task<IReadOnlyList<CompetitionOptionVm>> GetCompetitionOptionsAsync();

    /// <summary>Edit form with the current values.</summary>
    /// <param name="id">award_issued.id</param>
    Task<AwardIssuedFormVm> GetForEditAsync(long id);

    /// <summary>Fills the display data of a form shown again after an error (typed values are kept).</summary>
    /// <param name="form">Form posted by the browser</param>
    Task FillDisplayAsync(AwardIssuedFormVm form);

    /// <summary>Always refused: awards come from the ranking when the results are published (BR-30; kept for the app's old endpoint).</summary>
    /// <param name="form">Form data</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member issuing it</param>
    Task<long> CreateAsync(AwardIssuedFormVm form, long staffProfileId);

    /// <summary>Changes the date and the remarks of a given award (BR-32); another award or winner is refused.</summary>
    /// <param name="id">award_issued.id</param>
    /// <param name="form">Form data</param>
    /// <returns>Competition id of the award (to go back to its page)</returns>
    Task<long> UpdateAsync(long id, AwardIssuedFormVm form);

    /// <summary>
    /// Revokes (deletes) an award of a competition whose results are published (BR-33): the reason is required and
    /// written to the activity log. Before publishing it is refused: use <see cref="RemoveAsync"/>.
    /// </summary>
    /// <param name="id">award_issued.id</param>
    /// <param name="reason">Why the award is revoked</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member revoking it</param>
    /// <returns>Competition id of the revoked award (to go back to its page)</returns>
    Task<long> RevokeAsync(long id, string? reason, long staffProfileId);

    /// <summary>
    /// Takes an award away: a revoke (<see cref="RevokeAsync"/>, reason required) once the results are published,
    /// otherwise a plain removal before publishing (publishing gives the awards from the ranking anyway), logged as
    /// such with the reason when one is given.
    /// </summary>
    /// <returns>Competition id of the award (to go back to its page)</returns>
    Task<long> RemoveAsync(long id, string? reason, long staffProfileId);
}
