using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Common;

namespace InstituteOfFineArts.Web.ViewModels.Public;

/// <summary>
/// One entry of "Explore" in the gallery menu: the public paintings (BR-20), all of them or those with an award, for
/// sale or sold (BR-56). Each entry is a filter of /gallery/all; the app shows the same list.
/// </summary>
/// <param name="Key">Name in the API, e.g. "Awarded"</param>
/// <param name="Label">Text in the menus and page heading</param>
/// <param name="Intro">Text under the heading</param>
/// <param name="Awarded">Only paintings with an award</param>
/// <param name="Sale">For sale, sold or both</param>
public record ArtworkCollection(string Key, string Label, string Intro, bool Awarded = false, ArtworkSaleFilter? Sale = null)
{
    /// <summary>First part of the category in the API ("explore/Awarded").</summary>
    public const string Group = "explore";

    /// <summary>The entries, in menu order; the first one is every public painting.</summary>
    public static readonly IReadOnlyList<ArtworkCollection> Entries =
    [
        new("All", "All Artworks", "Every painting that won an award or was rated best in one of the institute's competitions."),
        new("Awarded", "Award-winning Artworks", "The paintings that received a prize when the results of their competition were published.", Awarded: true),
        new("ForSale", "Artworks for Sale", "Paintings on sale at a current or upcoming exhibition. The student receives the whole sale price.", Sale: ArtworkSaleFilter.ForSale),
        new("Sold", "Sold Artworks", "Paintings that found a new home at one of our exhibitions, with the price they were sold for.", Sale: ArtworkSaleFilter.Sold),
    ];

    /// <summary>Page of the entry.</summary>
    public string Url => "/gallery/all" + new ArtworkSearchVm { Awarded = Awarded, Sale = Sale }.ToQuery(1);

    /// <summary>The entry that fits the filters of the page; "All" when they are combined in another way.</summary>
    public static ArtworkCollection Of(ArtworkSearchVm? search)
        => Entries.FirstOrDefault(e => e.Awarded == (search?.Awarded ?? false) && e.Sale == search?.Sale) ?? Entries[0];
}

/// <summary>A public painting in a list (image, title, student, competition, award).</summary>
public record ArtworkCardVm(long SubmissionId, string Title, string StudentName, long CompetitionId, string CompetitionTitle,
    string? AwardName, bool HasThumbnail)
{
    /// <summary>Where it is for sale, was sold or is shown (BR-56); null when it never was at an exhibition.</summary>
    public ArtworkShowVm? Show { get; init; }
}

/// <summary>Sale filter of the gallery.</summary>
public enum ArtworkSaleFilter
{
    /// <summary>For sale at a current or upcoming exhibition.</summary>
    ForSale,

    /// <summary>Sold.</summary>
    Sold,
}

/// <summary>Order of the gallery.</summary>
public enum ArtworkSort
{
    /// <summary>Latest results first, then award rank (default).</summary>
    Newest,

    /// <summary>Oldest results first.</summary>
    Oldest,

    /// <summary>Title A–Z.</summary>
    Title,

    /// <summary>Student A–Z.</summary>
    Artist,
}

/// <summary>Search, filters, order and page of the gallery (/gallery/all).</summary>
public class ArtworkSearchVm
{
    /// <summary>Part of the painting's title, the student's name or the competition's title.</summary>
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string? Keyword { get; set; }

    /// <summary>Only paintings that received an award.</summary>
    public bool Awarded { get; set; }

    /// <summary>Only results published in this year.</summary>
    public int? Year { get; set; }

    /// <summary>For sale or sold.</summary>
    public ArtworkSaleFilter? Sale { get; set; }

    /// <summary>Order.</summary>
    public ArtworkSort Sort { get; set; } = ArtworkSort.Newest;

    /// <summary>Page number (1-based).</summary>
    public int Page { get; set; } = 1;

    /// <summary>True when something is filtered (the order does not count).</summary>
    public bool IsFiltered => !string.IsNullOrWhiteSpace(Keyword) || Awarded || Year != null || Sale != null;

    /// <summary>Query string that keeps the filters and the order, for another page.</summary>
    public string ToQuery(int page)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(Keyword)) parts.Add("Keyword=" + Uri.EscapeDataString(Keyword.Trim()));
        if (Awarded) parts.Add("Awarded=true");
        if (Year is { } year) parts.Add("Year=" + year);
        if (Sale is { } sale) parts.Add("Sale=" + sale);
        if (Sort != ArtworkSort.Newest) parts.Add("Sort=" + Sort);
        if (page > 1) parts.Add("Page=" + page);
        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }
}

/// <summary>A page of public paintings: an entry of "Explore", new arrivals or one competition's artworks.</summary>
public class ArtworkListVm
{
    /// <summary>Page heading.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Text under the heading.</summary>
    public string? Intro { get; set; }

    /// <summary>Last breadcrumb item.</summary>
    public string Crumb { get; set; } = string.Empty;

    /// <summary>Entry of "Explore" shown (null for new arrivals and a competition), to highlight it in the side menu.</summary>
    public ArtworkCollection? Collection { get; set; }

    /// <summary>Competition whose artworks are shown (null otherwise).</summary>
    public long? CompetitionId { get; set; }

    /// <summary>The paintings, paged.</summary>
    public PagedResult<ArtworkCardVm> Items { get; set; } = new();

    /// <summary>Filters of the page; null on the pages without a search form (new arrivals, one competition).</summary>
    public ArtworkSearchVm? Search { get; set; }

    /// <summary>Years with published results, newest first (options of the year filter).</summary>
    public IReadOnlyList<int> Years { get; set; } = [];

    /// <summary>Message when the list is empty.</summary>
    public string EmptyMessage { get; set; } = "No paintings here yet.";
}

/// <summary>A competition on the "Open Art Competitions" page (FE101 Commissions).</summary>
public record CompetitionShowcaseVm(long Id, string Title, string? Description, DateTime StartDate, DateTime EndDate,
    CompetitionStatus Status, bool HasCover, int SubmissionCount);

/// <summary>Tab of the "Open Art Competitions" page (?Tab=open|past|all).</summary>
public enum GalleryCompetitionTab
{
    /// <summary>Ongoing and upcoming competitions (default).</summary>
    Open,

    /// <summary>Competitions past their deadline: closed (results coming) and graded (results published).</summary>
    Past,

    /// <summary>Every competition.</summary>
    All,
}

/// <summary>
/// Filters of /gallery/competitions: tab, part of the title or code, status (calculated for today) and page.
/// With no filter at all the page shows its highlights (open competitions + the latest results).
/// </summary>
public class GalleryCompetitionSearchVm
{
    /// <summary>Which competitions the page lists.</summary>
    public GalleryCompetitionTab Tab { get; set; } = GalleryCompetitionTab.Open;

    /// <summary>Part of the title or the code.</summary>
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string? Keyword { get; set; }

    /// <summary>Only this status (BR-07, calculated for today). A status of another tab switches to that tab.</summary>
    public CompetitionStatus? Status { get; set; }

    /// <summary>Page number (1-based).</summary>
    public int Page { get; set; } = 1;

    /// <summary>True when nothing is filtered: the page shows its highlights instead of a paged list.</summary>
    public bool IsDefault => Tab == GalleryCompetitionTab.Open && string.IsNullOrWhiteSpace(Keyword) && Status == null && Page <= 1;

    /// <summary>Statuses listed by a tab.</summary>
    public static CompetitionStatus[] StatusesOf(GalleryCompetitionTab tab) => tab switch
    {
        GalleryCompetitionTab.Open => [CompetitionStatus.ONGOING, CompetitionStatus.UPCOMING],
        GalleryCompetitionTab.Past => [CompetitionStatus.CLOSED, CompetitionStatus.GRADED],
        _ => Enum.GetValues<CompetitionStatus>(),
    };

    /// <summary>The tab that lists a status (used when the status filter does not belong to the chosen tab).</summary>
    public static GalleryCompetitionTab TabOf(CompetitionStatus status)
        => status is CompetitionStatus.ONGOING or CompetitionStatus.UPCOMING ? GalleryCompetitionTab.Open : GalleryCompetitionTab.Past;
}

/// <summary>/gallery/competitions: the filters, then either the highlights (no filter) or a paged list.</summary>
public class GalleryCompetitionsPageVm
{
    /// <summary>Current filters (the tab may have been switched by the status filter).</summary>
    public GalleryCompetitionSearchVm Search { get; set; } = new();

    /// <summary>Open competitions + latest results, when nothing is filtered.</summary>
    public CompetitionShowcaseListVm? Highlights { get; set; }

    /// <summary>Paged competitions of the tab / filters, when something is filtered.</summary>
    public PagedResult<CompetitionShowcaseVm>? Results { get; set; }
}

/// <summary>Competitions for the showcase page: open ones (ongoing, upcoming) and the latest published results.</summary>
public class CompetitionShowcaseListVm
{
    /// <summary>Ongoing then upcoming competitions.</summary>
    public List<CompetitionShowcaseVm> Open { get; set; } = new();

    /// <summary>Most recently published (GRADED) competitions, newest first.</summary>
    public List<CompetitionShowcaseVm> Results { get; set; } = new();
}

/// <summary>
/// One public painting (FE101 artwork detail). Students' texts and evaluations stay private (BR-20).
/// <see cref="ImageIds"/>: its pictures (submission_image ids, cover first; BR-18), empty for older entries.
/// </summary>
public record ArtworkDetailVm(long SubmissionId, string Title, string StudentName, long CompetitionId, string CompetitionTitle,
    string? CompetitionDescription, string? AwardName, int? AwardRank, bool IsBest, DateTime SubmittedAt)
{
    /// <summary>Pictures of the artwork, cover first.</summary>
    public IReadOnlyList<long> ImageIds { get; init; } = [];

    /// <summary>Its exhibitions (BR-56), the one that matters most first.</summary>
    public IReadOnlyList<ArtworkShowVm> Shows { get; init; } = [];

    /// <summary>Other public paintings of the same competition.</summary>
    public IReadOnlyList<ArtworkCardVm> Related { get; init; } = [];
}
