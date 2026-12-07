using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Results of a competition (F-M05-08, task BE1-11; review 11/2026): the ranking from the jury's scores, the awards the
/// system gives from it, and publishing (CLOSED → GRADED, BR-08). Business rule violations throw BusinessException;
/// an unknown competition throws NotFoundException.
/// </summary>
public interface ICompetitionResultService
{
    /// <summary>
    /// Ranking of the fully graded entries, highest average first, with the place (equal averages share it) and the
    /// award: the awards that will be given (preview while CLOSED) or that were given (GRADED). Disqualified entries
    /// are listed last without a place.
    /// </summary>
    /// <param name="competitionId">Competition id</param>
    Task<IReadOnlyList<RankingRowVm>> GetRankingAsync(long competitionId);

    /// <summary>
    /// Before publishing: one sentence per award that tied entries would give to more winners than planned (BR-31), with the
    /// extra prize money. Nothing is blocked. Empty once the results are published.
    /// </summary>
    /// <param name="competitionId">Competition id</param>
    /// <param name="ranking">Its ranking (<see cref="GetRankingAsync"/>)</param>
    Task<IReadOnlyList<string>> GetTieWarningsAsync(long competitionId, IReadOnlyList<RankingRowVm> ranking);

    /// <summary>
    /// Publishes the results: only when the competition is CLOSED, has a jury and every entry is graded by every judge
    /// (BR-08). Recalculates every result with the current thresholds, gives the awards from the ranking (ties share
    /// the award, each winner gets the full prize, no BEST needed), then sets GRADED with who, when and the remarks.
    /// </summary>
    /// <param name="competitionId">Competition id</param>
    /// <param name="resultRemarks">General remarks about the results: "" = none, null = keep those of an earlier publishing</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member publishing</param>
    /// <returns>Number of awards given (0 → the page shows a warning)</returns>
    Task<int> PublishAsync(long competitionId, string? resultRemarks, long staffProfileId);

    /// <summary>
    /// Publishes on the "results" day of the timeline (BR-29): same rules as <see cref="PublishAsync"/>, remarks of an
    /// earlier publishing kept, no publisher recorded.
    /// </summary>
    /// <param name="competitionId">Competition id</param>
    /// <returns>Number of awards given</returns>
    Task<int> PublishAutomaticallyAsync(long competitionId);
}
