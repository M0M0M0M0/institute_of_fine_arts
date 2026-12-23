using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Public;
using InstituteOfFineArts.Web.Infrastructure.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace InstituteOfFineArts.Web.Controllers;

/// <summary>
/// Public browsing pages designed by FE101 (mega menu "Gallery" and "Competitions" showcase), with real data:
/// <list type="bullet">
/// <item>/gallery/all – all public paintings, with search and filters (awarded, for sale, sold: menu "Explore")</item>
/// <item>/gallery/new – those of the latest published competitions</item>
/// <item>/gallery/competitions – open competitions and latest results; /gallery/competitions/{id} – one competition;
///       /gallery/competitions/{id}/artworks – its public paintings</item>
/// <item>/gallery/artworks/{id} – one public painting</item>
/// </list>
/// Only public paintings are listed (BR-20); /gallery itself (awarded paintings) stays in HomeController.
/// Entries are submitted through the real student page (/student/submissions/new), which applies every rule.
/// </summary>
[AllowAnonymous]
[OutputCache(PolicyName = PublicPageCache.PolicyName)]
[Route("gallery")]
public class GalleryController : Controller
{
    private readonly IArtworkCatalogService _catalog;
    private readonly IPublicSiteService _site;

    public GalleryController(IArtworkCatalogService catalog, IPublicSiteService site)
    {
        _catalog = catalog;
        _site = site;
    }

    /// <summary>All public paintings, with the search form.</summary>
    /// <param name="search">Keyword, filters, order and page from the query string</param>
    [HttpGet("all")]
    public async Task<IActionResult> All([FromQuery] ArtworkSearchVm search)
    {
        search = ModelState.IsValid ? search : new ArtworkSearchVm();
        return View("Artworks", await _catalog.GetAllAsync(search.Page, search: search));
    }

    /// <summary>Paintings of the latest published competitions ("New Art This Month").</summary>
    [HttpGet("new")]
    public async Task<IActionResult> NewArrivals(int page = 1)
        => View("Artworks", await _catalog.GetNewArrivalsAsync(page));

    /// <summary>
    /// "Open Art Competitions", the main competition page: tabs Open / Past / All, search by title or code, status filter.
    /// With no filter: ongoing and upcoming competitions, then the latest results (highlights).
    /// </summary>
    [HttpGet("competitions")]
    public async Task<IActionResult> Competitions([FromQuery] GalleryCompetitionSearchVm search)
    {
        if (!ModelState.IsValid)
        {
            search = new GalleryCompetitionSearchVm();
        }
        var vm = new GalleryCompetitionsPageVm { Search = search };
        if (search.IsDefault)
        {
            vm.Highlights = await _catalog.GetShowcaseAsync();
        }
        else
        {
            vm.Results = await _catalog.SearchShowcaseAsync(search);
        }
        return View(vm);
    }

    /// <summary>One competition: overview, rules, prizes, deadline and the way to enter.</summary>
    [HttpGet("competitions/{id:long}")]
    public async Task<IActionResult> Competition(long id)
    {
        try
        {
            return View(await _site.GetCompetitionDetailsAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>Public paintings of one competition (once its results are published).</summary>
    [HttpGet("competitions/{id:long}/artworks")]
    public async Task<IActionResult> CompetitionArtworks(long id, int page = 1)
    {
        try
        {
            return View("Artworks", await _catalog.GetCompetitionArtworksAsync(id, page));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>One public painting (title, student, competition, award); private entries → 404.</summary>
    [HttpGet("artworks/{id:long}")]
    public async Task<IActionResult> Artwork(long id)
    {
        try
        {
            return View(await _catalog.GetArtworkAsync(id));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
