using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Public;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Public exhibition pages (F-M02-09, /exhibitions), open to guests and every role. Read only. Cancelled exhibitions are
/// left out; the paintings shown are the public ones (BR-20) with their price (BR-56), never the buyer.
/// </summary>
public interface IPublicExhibitionService
{
    /// <summary>Exhibitions of one tab, filtered by name / venue / city: ongoing, then upcoming, then finished (newest first).</summary>
    /// <param name="search">Tab, keyword, page (a page past the end shows the last one)</param>
    /// <param name="pageSize">Exhibitions per page</param>
    Task<PagedResult<PublicExhibitionCardVm>> SearchAsync(PublicExhibitionSearchVm search, int pageSize = 6);

    /// <summary>One exhibition with its public paintings; NotFoundException when unknown or cancelled.</summary>
    /// <param name="id">Exhibition id</param>
    /// <param name="page">Page of paintings</param>
    /// <param name="pageSize">Paintings per page</param>
    Task<PublicExhibitionDetailsVm> GetDetailsAsync(long id, int page, int pageSize = 12);

    /// <summary>Public paintings, published competitions, exhibitions that were not cancelled, public paintings sold.</summary>
    Task<HomeFiguresVm> GetFiguresAsync();
}
