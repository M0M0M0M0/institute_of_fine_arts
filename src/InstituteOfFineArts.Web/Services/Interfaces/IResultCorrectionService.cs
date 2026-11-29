using InstituteOfFineArts.Web.ViewModels.Admin.Results;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Correcting published results (review A7, decided 29/11/2026): disqualifying an entry after publishing (staff or
/// administrator, e.g. plagiarism found late) and reopening the results of a competition (administrator only, e.g. a
/// grading mistake). Both need a reason, which goes to the activity log.
/// </summary>
public interface IResultCorrectionService
{
    /// <summary>
    /// Disqualifies an entry of a published competition: result DISQUALIFIED, award revoked, out of the public pages
    /// and of the exhibitions (pending / accepted proposals rejected; a sale already made stays), student told.
    /// </summary>
    /// <param name="submissionId">Entry</param>
    /// <param name="reason">Why (required, at most 1000 characters)</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member or administrator</param>
    /// <returns>What was done, for the activity log</returns>
    Task<IReadOnlyList<string>> DisqualifyAsync(long submissionId, string? reason, long staffProfileId);

    /// <summary>
    /// Reopens the results of a published competition: back to CLOSED, the awards given by publishing are removed, the
    /// judges may change their grades and staff publish again. The jury is told.
    /// </summary>
    /// <param name="competitionId">Competition</param>
    /// <param name="reason">Why (required, at most 1000 characters)</param>
    /// <param name="adminProfileId">staff_profile.id of the administrator</param>
    /// <returns>What was done, for the activity log</returns>
    Task<IReadOnlyList<string>> ReopenAsync(long competitionId, string? reason, long adminProfileId);

    /// <summary>Published competitions, newest first (administrator's page).</summary>
    Task<IReadOnlyList<PublishedCompetitionVm>> GetPublishedAsync();

    /// <summary>A published competition with its entries and results (administrator's page), or 404.</summary>
    Task<PublishedResultsVm> GetResultsAsync(long competitionId);
}
