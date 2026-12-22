using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Public;
using InstituteOfFineArts.Web.Infrastructure.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace InstituteOfFineArts.Web.Controllers;

/// <summary>
/// Public home pages (task BE2-11; F-M02-01..04, 06..08; screens SCR-01, SCR-06), open to guests and every role:
/// GET / (home) · GET /gallery (awarded paintings) · GET /about (static page) · GET /privacy, /contact, /faq (static pages).
/// </summary>
[AllowAnonymous]
[OutputCache(PolicyName = PublicPageCache.PolicyName)]
public class HomeController : Controller
{
    /// <summary>Public queries.</summary>
    private readonly IPublicSiteService _site;

    /// <summary>Exhibitions with their pictures.</summary>
    private readonly IPublicExhibitionService _exhibitions;

    /// <summary>Competitions with their covers.</summary>
    private readonly IArtworkCatalogService _catalog;

    /// <summary>Receives the services through Dependency Injection.</summary>
    public HomeController(IPublicSiteService site, IPublicExhibitionService exhibitions, IArtworkCatalogService catalog)
    {
        _site = site;
        _exhibitions = exhibitions;
        _catalog = catalog;
    }

    /// <summary>Open competitions, latest winners, current and upcoming exhibitions, figures of the institute.</summary>
    public async Task<IActionResult> Index()
        => View(new HomePageVm
        {
            Home = await _site.GetHomeAsync(),
            OpenCompetitions = (await _catalog.GetShowcaseAsync()).Open,
            Exhibitions = (await _exhibitions.SearchAsync(new PublicExhibitionSearchVm(), 3)).Items,
            Figures = await _exhibitions.GetFiguresAsync(),
        });

    /// <summary>Thumbnails of the awarded paintings of GRADED competitions, paged.</summary>
    /// <param name="page">Page number (1-based)</param>
    [HttpGet("/gallery")]
    public async Task<IActionResult> Gallery(int page = 1)
        => View(await _site.GetGalleryAsync(page));

    /// <summary>Static page about the institute and how to contact it.</summary>
    [HttpGet("/about")]
    public IActionResult About()
        => View();

    /// <summary>What personal data the site keeps and who sees it (static page).</summary>
    [HttpGet("/privacy")]
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Contact details and map of the institute (static page, FE101).</summary>
    [HttpGet("/contact")]
    public IActionResult Contact()
        => View();

    /// <summary>Frequently asked questions (static page, FE101).</summary>
    [HttpGet("/faq")]
    public IActionResult Faq()
        => View();


}
