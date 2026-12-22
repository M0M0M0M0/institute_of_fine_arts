using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.ViewModels.Public;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// Public exhibition pages (F-M02-09) and the sale state of the paintings in the gallery (BR-56): cancelled exhibitions,
/// undecided proposals, private paintings and buyers are never shown; the gallery search filters and sorts.
/// </summary>
public sealed class PublicExhibitionServiceTests : IDisposable
{
    private static readonly DateOnly Today = DateTimeHelper.Today;

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly StaffProfile _staff;
    private readonly StudentProfile _an;
    private readonly StudentProfile _binh;
    private readonly Customer _buyer;
    private readonly Competition _competition;

    public PublicExhibitionServiceTests()
    {
        _staff = new StaffProfile
        {
            StaffCode = "NV0001", JoinedDate = new DateOnly(2024, 1, 1),
            Account = new Account { Username = "staff01", FullName = "Le Minh Hoang", Email = "s@ifa.local", Role = Role.STAFF, PasswordHash = "x" },
        };
        _an = Student("HV0001", "Nguyen Van An");
        _binh = Student("HV0002", "Tran Thi Binh");
        _buyer = new Customer { FullName = "Secret Buyer", Phone = "0900000000" };
        _db.AddRange(_staff, _an, _binh, _buyer);
        _db.SaveChanges();
        _competition = Competition("Autumn", DateTimeHelper.Now.AddDays(-5));
    }

    public void Dispose() => _db.Dispose();

    private PublicExhibitionService Service => new(_db);

    private ArtworkCatalogService Catalog => new(_db);

    private static StudentProfile Student(string code, string name) => new()
    {
        StudentCode = code, EnrollmentDate = new DateOnly(2025, 9, 1), CourseName = "Painting",
        Account = new Account { Username = code, FullName = name, Email = code + "@ifa.local", Role = Role.STUDENT, PasswordHash = "x" },
    };

    private Competition Competition(string title, DateTime publishedAt)
    {
        var c = new Competition
        {
            Code = "X" + Guid.NewGuid().ToString("N")[..8], Title = title, StartDate = publishedAt.AddDays(-40), EndDate = publishedAt.AddDays(-10),
            Status = CompetitionStatus.GRADED, PublishedAt = publishedAt, CreatedBy = _staff.Id,
        };
        c.Awards.Add(new CompetitionAward { AwardName = "First Prize", Rank = 1, PrizeValue = 300m, Quantity = 5 });
        _db.Competitions.Add(c);
        _db.SaveChanges();
        return c;
    }

    private Submission Painting(string title, Rating rating = Rating.BEST, bool award = false, StudentProfile? by = null, Competition? c = null)
    {
        c ??= _competition;
        var s = new Submission
        {
            CompetitionId = c.Id, StudentId = (by ?? _an).Id, Title = title, ImagePath = "p.jpg", ThumbnailPath = "t.jpg",
            OriginalFileName = "p.jpg", FileSize = 10, TextContent = "A poem", SubmittedAt = c.StartDate.AddDays(1),
        };
        _db.Submissions.Add(s);
        _db.SaveChanges();
        _db.Evaluations.Add(new Evaluation { SubmissionId = s.Id, EvaluatedBy = _staff.Id, Rating = rating, PositivePoints = "p", EvaluatedAt = DateTimeHelper.Now });
        if (award)
        {
            _db.AwardsIssued.Add(new AwardIssued { CompetitionAwardId = c.Awards.Single().Id, SubmissionId = s.Id, IssuedBy = _staff.Id, IssuedDate = Today });
        }
        _db.SaveChanges();
        return s;
    }

    private Exhibition Exhibition(string name, int startIn, int endIn, bool cancelled = false, string city = "Hanoi")
    {
        var e = new Exhibition
        {
            Name = name, Venue = "Art Museum", City = city, StartDate = Today.AddDays(startIn), EndDate = Today.AddDays(endIn),
            CancelledAt = cancelled ? DateTimeHelper.Now : null, CreatedBy = _staff.Id,
        };
        _db.Exhibitions.Add(e);
        _db.SaveChanges();
        return e;
    }

    private void Hang(Exhibition e, Submission s, EntryStatus status, decimal? asking = 100m, decimal? sold = null)
    {
        _db.ExhibitionEntries.Add(new ExhibitionEntry
        {
            ExhibitionId = e.Id, SubmissionId = s.Id, Status = status, AskingPrice = asking, SoldPrice = sold,
            SoldDate = sold == null ? null : e.StartDate, CustomerId = sold == null ? null : _buyer.Id, ProposedBy = _an.AccountId,
        });
        _db.SaveChanges();
    }

    private async Task<string[]> Names(PublicExhibitionTab tab, string? keyword = null)
        => (await Service.SearchAsync(new PublicExhibitionSearchVm { Tab = tab, Keyword = keyword })).Items.Select(e => e.Name).ToArray();

    /// <summary>Tabs and order: open now (closing first), then upcoming (soonest first), then finished (newest first).</summary>
    [Fact]
    public async Task Search_TabsOrderAndKeyword()
    {
        Exhibition("Old", -60, -50);
        Exhibition("Recent", -20, -10);
        Exhibition("Later", 20, 30);
        Exhibition("Soon", 5, 10, city: "Hue");
        Exhibition("Long", -3, 9);
        Exhibition("Last day", -3, 0);
        Exhibition("Cancelled", 2, 4, cancelled: true);

        Assert.Equal(new[] { "Last day", "Long", "Soon", "Later" }, await Names(PublicExhibitionTab.Current));
        Assert.Equal(new[] { "Recent", "Old" }, await Names(PublicExhibitionTab.Past));
        Assert.Equal(new[] { "Last day", "Long", "Soon", "Later", "Recent", "Old" }, await Names(PublicExhibitionTab.All));
        Assert.Equal(new[] { "Soon" }, await Names(PublicExhibitionTab.All, " Hue "));
        Assert.Equal(6, (await Names(PublicExhibitionTab.All, "Museum")).Length);
    }

    /// <summary>A page past the end shows the last one; the status is the one of today.</summary>
    [Fact]
    public async Task Search_Paged()
    {
        for (var i = 0; i < 3; i++) Exhibition($"E{i}", -1, 5 + i);

        var page = await Service.SearchAsync(new PublicExhibitionSearchVm { Page = 9 }, pageSize: 2);

        Assert.Equal((2, 3), (page.Page, page.TotalCount));
        Assert.Equal(ExhibitionStatus.ONGOING, Assert.Single(page.Items).Status);
    }

    /// <summary>
    /// Only accepted / sold / unsold paintings count; private ones (BR-20) are counted but not listed; the picture is the
    /// awarded painting.
    /// </summary>
    [Fact]
    public async Task Details_ListsOnlyPublicPaintings()
    {
        var e = Exhibition("Open", -2, 5);
        var best = Painting("Best");
        var awarded = Painting("Awarded", Rating.BETTER, award: true);
        Hang(e, best, EntryStatus.ACCEPTED);
        Hang(e, awarded, EntryStatus.SOLD, 100m, 120m);
        Hang(e, Painting("Private", Rating.GOOD), EntryStatus.ACCEPTED);
        Hang(e, Painting("Waiting"), EntryStatus.PENDING);
        Hang(e, Painting("Refused"), EntryStatus.REJECTED);
        Hang(e, Painting("Withdrawn"), EntryStatus.WITHDRAWN);

        var vm = await Service.GetDetailsAsync(e.Id, 1);

        Assert.Equal(new[] { awarded.Id, best.Id }, vm.Paintings.Items.Select(p => p.SubmissionId));
        Assert.Equal((3, 1, 1), (vm.Exhibition.PaintingCount, vm.VenueOnlyCount, vm.SoldCount));
        Assert.Equal(awarded.Id, vm.Exhibition.CoverSubmissionId);
        Assert.Equal((ArtworkSaleState.Sold, 120m), (vm.Paintings.Items[0].Show!.State, vm.Paintings.Items[0].Show!.Price));
        Assert.Equal((ArtworkSaleState.ForSale, 100m), (vm.Paintings.Items[1].Show!.State, vm.Paintings.Items[1].Show!.Price));
    }

    /// <summary>Unknown and cancelled exhibitions → 404.</summary>
    [Fact]
    public async Task Details_CancelledOrUnknown_NotFound()
    {
        var cancelled = Exhibition("Cancelled", 2, 4, cancelled: true);

        await Assert.ThrowsAsync<NotFoundException>(() => Service.GetDetailsAsync(cancelled.Id, 1));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.GetDetailsAsync(999, 1));
    }

    /// <summary>
    /// State of a painting: a sale wins over everything; an asking price is only shown while the exhibition is not over;
    /// a waiting proposal shows nothing.
    /// </summary>
    [Fact]
    public async Task Artwork_ShowsItsSaleState()
    {
        var past = Exhibition("Past", -30, -20);
        var open = Exhibition("Open", -2, 5);
        var next = Exhibition("Next", 10, 20);
        var forSale = Painting("For sale");
        Hang(past, forSale, EntryStatus.UNSOLD);
        Hang(next, forSale, EntryStatus.ACCEPTED, 150m);
        Hang(open, forSale, EntryStatus.ACCEPTED, 100m);
        var sold = Painting("Sold");
        Hang(past, sold, EntryStatus.SOLD, 100m, 90m);
        var display = Painting("Display");
        Hang(open, display, EntryStatus.ACCEPTED, null);
        var over = Painting("Over");
        Hang(past, over, EntryStatus.ACCEPTED);     // the nightly job has not marked it UNSOLD yet
        var waiting = Painting("Waiting");
        Hang(next, waiting, EntryStatus.PENDING);
        var called = Painting("Called off");
        Hang(Exhibition("Cancelled", 2, 4, cancelled: true), called, EntryStatus.ACCEPTED);

        var shows = (await Catalog.GetArtworkAsync(forSale.Id)).Shows;
        Assert.Equal(new[] { "Open", "Next", "Past" }, shows.Select(s => s.ExhibitionName));
        Assert.Equal(new decimal?[] { 100m, 150m, null }, shows.Select(s => s.Price));

        var sale = Assert.Single((await Catalog.GetArtworkAsync(sold.Id)).Shows);
        Assert.Equal((ArtworkSaleState.Sold, 90m, (DateOnly?)past.StartDate), (sale.State, sale.Price, sale.SoldDate));
        Assert.Equal(ArtworkSaleState.OnDisplay, Assert.Single((await Catalog.GetArtworkAsync(display.Id)).Shows).State);
        var finished = Assert.Single((await Catalog.GetArtworkAsync(over.Id)).Shows);
        Assert.Equal((ArtworkSaleState.Past, (decimal?)null), (finished.State, finished.Price));
        Assert.Empty((await Catalog.GetArtworkAsync(waiting.Id)).Shows);
        Assert.Empty((await Catalog.GetArtworkAsync(called.Id)).Shows);
    }

    /// <summary>The public models have no field for the buyer, the payment or the notes.</summary>
    [Fact]
    public void PublicModels_NeverCarryTheBuyer()
    {
        var names = new[] { typeof(ArtworkShowVm), typeof(ArtworkCardVm), typeof(ArtworkDetailVm), typeof(PublicExhibitionDetailsVm), typeof(PublicExhibitionCardVm) }
            .SelectMany(t => t.GetProperties()).Select(p => p.Name);

        Assert.DoesNotContain(names, n => n.Contains("Customer") || n.Contains("Buyer") || n.Contains("Paid") || n.Contains("Notes"));
    }

    /// <summary>Gallery search: keyword in the title, the student or the competition; award, year and sale filters; categories too.</summary>
    [Fact]
    public async Task Gallery_Search()
    {
        var older = Competition("Harbor Week", DateTimeHelper.Now.AddYears(-2));
        var boat = Painting("Oil Boat", c: older);
        var tree = Painting("Oil Tree", award: true, by: _binh);
        var stone = Painting("Stone");
        var open = Exhibition("Open", -2, 5);
        Hang(open, tree, EntryStatus.ACCEPTED);
        Hang(open, stone, EntryStatus.SOLD, 100m, 100m);
        Hang(Exhibition("Past", -30, -20), boat, EntryStatus.ACCEPTED);

        async Task<string[]> Find(ArtworkSearchVm s) => (await Catalog.GetAllAsync(1, search: s)).Items.Items.Select(i => i.Title).ToArray();

        Assert.Equal(new[] { "Oil Boat" }, await Find(new ArtworkSearchVm { Keyword = " Harbor " }));
        Assert.Equal(new[] { "Oil Tree" }, await Find(new ArtworkSearchVm { Keyword = "Binh" }));
        Assert.Equal(new[] { "Stone" }, await Find(new ArtworkSearchVm { Keyword = "Stone" }));
        Assert.Equal(new[] { "Oil Tree" }, await Find(new ArtworkSearchVm { Awarded = true }));
        Assert.Equal(new[] { "Oil Boat" }, await Find(new ArtworkSearchVm { Year = older.PublishedAt!.Value.Year }));
        Assert.Equal(new[] { "Oil Tree" }, await Find(new ArtworkSearchVm { Sale = ArtworkSaleFilter.ForSale }));
        Assert.Equal(new[] { "Stone" }, await Find(new ArtworkSearchVm { Sale = ArtworkSaleFilter.Sold }));
        Assert.Empty(await Find(new ArtworkSearchVm { Keyword = "Nothing" }));

        var oil = await Catalog.GetCategoryAsync(Catalog.FindCategory("medium", "OilPaintings")!, 1,
            search: new ArtworkSearchVm { Keyword = "Oil", Sort = ArtworkSort.Oldest });
        Assert.Equal(new[] { "Oil Boat", "Oil Tree" }, oil.Items.Items.Select(i => i.Title));
        Assert.Equal(2, oil.Years.Count);
    }

    /// <summary>The orders of the gallery.</summary>
    [Fact]
    public async Task Gallery_Sort()
    {
        var older = Competition("Older", DateTimeHelper.Now.AddYears(-1));
        Painting("B", by: _binh);
        Painting("C", c: older);
        Painting("A", by: _binh, c: older);

        async Task<string> Order(ArtworkSort sort)
            => string.Concat((await Catalog.GetAllAsync(1, search: new ArtworkSearchVm { Sort = sort })).Items.Items.Select(i => i.Title));

        Assert.Equal("BCA", await Order(ArtworkSort.Newest));
        Assert.Equal("CAB", await Order(ArtworkSort.Oldest));
        Assert.Equal("ABC", await Order(ArtworkSort.Title));
        Assert.Equal("CAB", await Order(ArtworkSort.Artist));
    }

    /// <summary>Links to another page keep the filters and escape the keyword.</summary>
    [Fact]
    public void SearchQuery_KeepsFilters()
    {
        Assert.Equal("", new ArtworkSearchVm().ToQuery(1));
        Assert.Equal("?Keyword=a%26b&Awarded=true&Year=2025&Sale=Sold&Sort=Title&Page=3",
            new ArtworkSearchVm { Keyword = " a&b ", Awarded = true, Year = 2025, Sale = ArtworkSaleFilter.Sold, Sort = ArtworkSort.Title }.ToQuery(3));
    }

    /// <summary>Related paintings: public ones of the same competition, never the painting itself.</summary>
    [Fact]
    public async Task Artwork_Related()
    {
        var one = Painting("One");
        var two = Painting("Two");
        Painting("Private", Rating.GOOD);
        Painting("Elsewhere", c: Competition("Other", DateTimeHelper.Now.AddDays(-50)));

        Assert.Equal(two.Id, Assert.Single((await Catalog.GetArtworkAsync(one.Id)).Related).SubmissionId);
    }

    /// <summary>Figures of the home page.</summary>
    [Fact]
    public async Task Figures()
    {
        Hang(Exhibition("Open", -2, 5), Painting("Sold"), EntryStatus.SOLD, 100m, 100m);
        Exhibition("Cancelled", 2, 4, cancelled: true);
        Painting("Private", Rating.GOOD);

        Assert.Equal(new HomeFiguresVm(1, 1, 1, 1), await Service.GetFiguresAsync());
    }
}
