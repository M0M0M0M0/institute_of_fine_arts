using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Competitions managed by staff (M05, task BE1-05): create, search, details, edit (BR-10), delete (BR-11).
/// Business rule violations throw BusinessException (with the form field when there is one);
/// unknown ids throw NotFoundException.
/// </summary>
public interface ICompetitionService
{
    /// <summary>Searches competitions by keyword, calculated status and date range, newest start first.</summary>
    Task<PagedResult<CompetitionListItemVm>> SearchAsync(CompetitionSearchVm search, int pageSize = 10, long? judgeId = null);

    /// <summary>Details with awards, number of entries, status and what staff may do.</summary>
    Task<CompetitionDetailsVm> GetDetailsAsync(long id, long? judgeId = null);

    /// <summary>Current values for the edit form. Throws BusinessException when results are published (read only).</summary>
    Task<CompetitionFormVm> GetForEditAsync(long id);

    /// <summary>Award rows of a competition for its edit form (by rank), with how many times each one was given.</summary>
    /// <param name="competitionId">Competition id</param>
    Task<List<CompetitionAwardRowVm>> AwardRowsAsync(long competitionId);

    /// <summary>Creates a competition with a generated code (CTyyyy-nn) and optional cover; returns its id.</summary>
    /// <param name="form">Form data</param>
    /// <param name="staffProfileId">staff_profile.id of the creator</param>
    Task<long> CreateAsync(CompetitionFormVm form, long staffProfileId);

    /// <summary>Fills the choices of the jury (active teachers) and criteria (library) of a form, and whether the criteria are locked.</summary>
    /// <param name="form">Form to fill (its chosen judges / criteria stay listed even when inactive)</param>
    Task FillJuryOptionsAsync(CompetitionFormVm form);

    /// <summary>Saves changes within BR-10 (entries exist → only extend the end date, description, rules, cover).</summary>
    /// <returns>What changed (fields with old → new value, awards added / changed / removed), for the history</returns>
    Task<IReadOnlyList<string>> UpdateAsync(long id, CompetitionFormVm form);

    /// <summary>Deletes a competition without entries, with its awards and cover (BR-11).</summary>
    Task DeleteAsync(long id);
}
