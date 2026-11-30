using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.ExhibitionEntries;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Exhibition entries managed by staff (tasks BE1-12, BE1-13; F-M09-05, 06, 08, 09; SCR-30, SCR-31): list and search,
/// direct create with the student's price, accept / reject proposals, record the sale or UNSOLD, record the payment
/// to the student, delete before the exhibition. Business rule violations throw BusinessException (with the form
/// field when there is one); unknown ids throw NotFoundException.
/// </summary>
public interface IExhibitionEntryService
{
    /// <summary>Entries with filters (exhibition, status, paid, student) and paging, newest first.</summary>
    /// <param name="search">Filters</param>
    /// <param name="pageSize">Rows per page</param>
    Task<PagedResult<EntryListItemVm>> SearchAsync(EntrySearchVm search, int pageSize = 10);

    /// <summary>Every exhibition, newest first (options of the exhibition filter).</summary>
    Task<List<EntryExhibitionOptionVm>> GetExhibitionOptionsAsync();

    /// <summary>Empty direct-create form with the paintings that may be sent. Throws BusinessException when the exhibition is not UPCOMING.</summary>
    /// <param name="exhibitionId">Exhibition id</param>
    Task<EntryCreateFormVm> GetNewFormAsync(long exhibitionId);

    /// <summary>Creates an ACCEPTED entry with the student's price and the note about its source (BR-40..BR-43); returns its id.</summary>
    /// <param name="form">Form data</param>
    /// <param name="staffProfileId">staff_profile.id of the signed-in staff member (ReviewedBy)</param>
    /// <param name="accountId">account.id of the signed-in staff member (ProposedBy)</param>
    Task<long> CreateAsync(EntryCreateFormVm form, long staffProfileId, long accountId);

    /// <summary>Details with the allowed actions and default form values.</summary>
    /// <param name="id">Entry id</param>
    Task<EntryDetailsVm> GetDetailsAsync(long id);

    /// <summary>PENDING → ACCEPTED while the exhibition is UPCOMING.</summary>
    /// <param name="id">Entry id</param>
    /// <param name="staffProfileId">staff_profile.id of the reviewer</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    Task AcceptAsync(long id, long staffProfileId, string? version = null);

    /// <summary>PENDING → REJECTED with a reason.</summary>
    /// <param name="id">Entry id</param>
    /// <param name="form">Reason</param>
    /// <param name="staffProfileId">staff_profile.id of the reviewer</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    Task RejectAsync(long id, RejectFormVm form, long staffProfileId, string? version = null);

    /// <summary>ACCEPTED → SOLD with sold price, sale date and customer (BR-44).</summary>
    /// <param name="id">Entry id</param>
    /// <param name="form">Sale data</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member recording the sale</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    Task MarkSoldAsync(long id, SoldFormVm form, long staffProfileId, string? version = null);

    /// <summary>ACCEPTED → UNSOLD after the exhibition has finished.</summary>
    /// <param name="id">Entry id</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    Task MarkUnsoldAsync(long id, long staffProfileId, string? version = null);

    /// <summary>Records the payment of the full sale price to the student (BR-45); the entry must be SOLD.</summary>
    /// <param name="id">Entry id</param>
    /// <param name="form">Amount and date</param>
    /// <param name="staffProfileId">staff_profile.id of the staff member recording the payment</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    Task MarkPaidAsync(long id, PaidFormVm form, long staffProfileId, string? version = null);

    /// <summary>
    /// Deletes an entry that is not SOLD/UNSOLD while its exhibition has not started. A reason is required and sent to
    /// the student unless the entry was already rejected (review B14).
    /// </summary>
    /// <param name="id">Entry id</param>
    /// <param name="reason">Why (required, at most 300 characters)</param>
    /// <param name="version">Version of the entry on the page the action came from (BR-52; null = not checked here)</param>
    /// <returns>Id of the exhibition the entry belonged to</returns>
    Task<long> DeleteAsync(long id, string? reason, string? version = null);

    /// <summary>
    /// Administrator only (review B14, decided 29/11/2026): voids a sale that has not been paid to the student yet
    /// (entered by mistake, or the buyer gave the painting back). Reason required; SOLD → ACCEPTED (exhibition still
    /// running) or UNSOLD (ended); sale price, date and buyer are cleared; the student is told. Returns the changes for
    /// the activity log.
    /// </summary>
    /// <param name="id">exhibition_entry.id</param>
    /// <param name="reason">Why (required, at most 300 characters)</param>
    /// <param name="adminProfileId">staff_profile.id of the administrator</param>
    Task<IReadOnlyList<string>> VoidSaleAsync(long id, string? reason, long adminProfileId);

    /// <summary>Sales that can still be voided (SOLD, not paid to the student), newest first.</summary>
    Task<List<VoidableSaleVm>> GetVoidableSalesAsync();

    /// <summary>
    /// "Finish" a finished exhibition: its accepted, unsold paintings become UNSOLD in one save (the rule the status job
    /// applies every night). Returns how many changed.
    /// </summary>
    /// <param name="exhibitionId">exhibition.id</param>
    /// <param name="staffProfileId">Who does it</param>
    Task<int> FinishAsync(long exhibitionId, long staffProfileId);
}
