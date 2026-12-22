using System.ComponentModel.DataAnnotations;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Common;

namespace InstituteOfFineArts.Web.ViewModels.Public;

/// <summary>What the public sees about a painting at an exhibition (BR-56).</summary>
public enum ArtworkSaleState
{
    /// <summary>At a current or upcoming exhibition, with the student's asking price.</summary>
    ForSale,

    /// <summary>Sold at the exhibition, with the price and the date.</summary>
    Sold,

    /// <summary>At a current or upcoming exhibition, shown only.</summary>
    OnDisplay,

    /// <summary>Was shown at an exhibition that is over, not sold.</summary>
    Past,
}

/// <summary>
/// One exhibition of a painting, as shown to the public (BR-56): where, when and the price. The buyer, the payment to the
/// student and the staff's notes are never part of it.
/// </summary>
/// <param name="Price">Asking price when for sale, sale price when sold, otherwise null</param>
public record ArtworkShowVm(long ExhibitionId, string ExhibitionName, string Venue, string City, DateOnly StartDate, DateOnly EndDate,
    ExhibitionStatus ExhibitionStatus, ArtworkSaleState State, decimal? Price, DateOnly? SoldDate);

/// <summary>Tab of the public exhibition page (?Tab=current|past|all).</summary>
public enum PublicExhibitionTab
{
    /// <summary>Ongoing and upcoming exhibitions (default).</summary>
    Current,

    /// <summary>Finished exhibitions.</summary>
    Past,

    /// <summary>Every exhibition that was not cancelled.</summary>
    All,
}

/// <summary>Filters of /exhibitions.</summary>
public class PublicExhibitionSearchVm
{
    /// <summary>Which exhibitions the page lists.</summary>
    public PublicExhibitionTab Tab { get; set; } = PublicExhibitionTab.Current;

    /// <summary>Part of the name, the venue or the city.</summary>
    [StringLength(100)]
    public string? Keyword { get; set; }

    /// <summary>Page number (1-based).</summary>
    public int Page { get; set; } = 1;
}

/// <summary>An exhibition in a public list.</summary>
public class PublicExhibitionCardVm
{
    /// <summary>Exhibition id.</summary>
    public long Id { get; set; }

    /// <summary>Name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description (rich text, BR-50).</summary>
    public string? Description { get; set; }

    /// <summary>Venue.</summary>
    public string Venue { get; set; } = string.Empty;

    /// <summary>City / province.</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>First day.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Last day.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Status for today (BR-42).</summary>
    public ExhibitionStatus Status { get; set; }

    /// <summary>Paintings accepted at the exhibition (sold ones included).</summary>
    public int PaintingCount { get; set; }

    /// <summary>Public painting used as the picture of the exhibition, or null.</summary>
    public long? CoverSubmissionId { get; set; }
}

/// <summary>/exhibitions: filters and the paged list.</summary>
public class PublicExhibitionsPageVm
{
    /// <summary>Current filters.</summary>
    public PublicExhibitionSearchVm Search { get; set; } = new();

    /// <summary>Exhibitions of the tab.</summary>
    public PagedResult<PublicExhibitionCardVm> Results { get; set; } = new();
}

/// <summary>/exhibitions/{id}: facts and paintings.</summary>
public class PublicExhibitionDetailsVm
{
    /// <summary>Name, place, dates, status, number of paintings.</summary>
    public PublicExhibitionCardVm Exhibition { get; set; } = new();

    /// <summary>Organizer.</summary>
    public string? Organizer { get; set; }

    /// <summary>Public paintings of the exhibition (BR-20), paged; each card carries its price at this exhibition.</summary>
    public PagedResult<ArtworkCardVm> Paintings { get; set; } = new();

    /// <summary>Paintings sold here.</summary>
    public int SoldCount { get; set; }

    /// <summary>Accepted paintings that are not public (BR-20): only counted, seen at the venue.</summary>
    public int VenueOnlyCount => Exhibition.PaintingCount - Paintings.TotalCount;
}

/// <summary>Figures of the institute shown on the home page.</summary>
public record HomeFiguresVm(int Paintings, int Competitions, int Exhibitions, int Sold);

/// <summary>Everything on the web home page.</summary>
public class HomePageVm
{
    /// <summary>Latest results and the lists shared with the app.</summary>
    public HomeVm Home { get; set; } = new();

    /// <summary>Ongoing, then upcoming competitions, with their covers.</summary>
    public IReadOnlyList<CompetitionShowcaseVm> OpenCompetitions { get; set; } = [];

    /// <summary>Current and next exhibitions.</summary>
    public IReadOnlyList<PublicExhibitionCardVm> Exhibitions { get; set; } = [];

    /// <summary>Figures of the institute.</summary>
    public HomeFiguresVm Figures { get; set; } = new(0, 0, 0, 0);
}
