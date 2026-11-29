using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Exhibitions;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Exhibitions managed by Staff and Manager (M09, task BE2-09; F-M09-01, F-M09-02): create, search, details,
/// edit, delete (BR-42). Business rule violations throw BusinessException (with the form field when there is one);
/// unknown ids throw NotFoundException.
/// </summary>
public interface IExhibitionService
{
    /// <summary>Searches exhibitions by name, city, calculated status and date range, newest start first.</summary>
    Task<PagedResult<ExhibitionListItemVm>> SearchAsync(ExhibitionSearchVm search, int pageSize = 10);

    /// <summary>Details with status, creator and the number of entries for each entry status.</summary>
    Task<ExhibitionDetailsVm> GetDetailsAsync(long id);

    /// <summary>Current values for the edit form, with the flags that lock the dates.</summary>
    Task<ExhibitionFormVm> GetForEditAsync(long id);

    /// <summary>Creates an exhibition; returns its id.</summary>
    /// <param name="form">Form data</param>
    /// <param name="staffProfileId">staff_profile.id of the creator (STAFF or MANAGER account)</param>
    Task<long> CreateAsync(ExhibitionFormVm form, long staffProfileId);

    /// <summary>Saves changes; dates are limited once artworks have been sent (see ExhibitionService).</summary>
    /// <returns>What changed (field: old → new), for the exhibition's history</returns>
    Task<IReadOnlyList<string>> UpdateAsync(long id, ExhibitionFormVm form);

    /// <summary>Deletes an exhibition without entries (BR-42, US-12 AC2).</summary>
    Task DeleteAsync(long id);

    /// <summary>
    /// Cancels an exhibition that has not started (review B14, decided 29/11/2026): reason required (at most 300
    /// characters); it becomes CANCELLED and read only; its pending and accepted paintings become WITHDRAWN and their
    /// students are told. Returns the changes for the activity log.
    /// </summary>
    /// <param name="id">exhibition.id</param>
    /// <param name="reason">Why it is cancelled</param>
    /// <param name="staffProfileId">Who cancels it</param>
    Task<IReadOnlyList<string>> CancelAsync(long id, string? reason, long staffProfileId);
}
