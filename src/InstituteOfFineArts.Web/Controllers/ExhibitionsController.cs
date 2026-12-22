using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Public;
using InstituteOfFineArts.Web.Infrastructure.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace InstituteOfFineArts.Web.Controllers;

/// <summary>
/// Public exhibitions (F-M02-09), open to guests and every role:
/// GET /exhibitions (tabs current / past / all, search) · GET /exhibitions/{id} (place, dates, paintings and prices).
/// </summary>
[AllowAnonymous]
[OutputCache(PolicyName = PublicPageCache.PolicyName)]
[Route("exhibitions")]
public class ExhibitionsController : Controller
{
    /// <summary>Public exhibition queries.</summary>
    private readonly IPublicExhibitionService _exhibitions;

    /// <summary>Receives the service through Dependency Injection.</summary>
    public ExhibitionsController(IPublicExhibitionService exhibitions) => _exhibitions = exhibitions;

    /// <summary>List of exhibitions.</summary>
    /// <param name="search">Tab, keyword and page from the query string</param>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] PublicExhibitionSearchVm search)
    {
        if (!ModelState.IsValid)
        {
            search = new PublicExhibitionSearchVm();
        }
        return View(new PublicExhibitionsPageVm { Search = search, Results = await _exhibitions.SearchAsync(search) });
    }

    /// <summary>One exhibition; an unknown or cancelled one gives 404.</summary>
    /// <param name="id">Exhibition id</param>
    /// <param name="page">Page of paintings</param>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, int page = 1)
    {
        try
        {
            return View(await _exhibitions.GetDetailsAsync(id, page));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
