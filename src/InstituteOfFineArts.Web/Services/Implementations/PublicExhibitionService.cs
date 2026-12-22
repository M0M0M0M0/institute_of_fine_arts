using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Public;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>Public exhibition pages (see <see cref="IPublicExhibitionService"/>).</summary>
public class PublicExhibitionService : IPublicExhibitionService
{
    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Receives the DbContext through Dependency Injection.</summary>
    public PublicExhibitionService(AppDbContext db) => _db = db;

    /// <inheritdoc />
    public async Task<PagedResult<PublicExhibitionCardVm>> SearchAsync(PublicExhibitionSearchVm search, int pageSize = 6)
    {
        var today = DateTimeHelper.Today;
        var query = _db.Exhibitions.AsNoTracking().Where(e => e.CancelledAt == null);
        query = search.Tab switch
        {
            PublicExhibitionTab.Current => query.Where(e => e.EndDate >= today),
            PublicExhibitionTab.Past => query.Where(e => e.EndDate < today),
            _ => query,
        };
        if (!string.IsNullOrWhiteSpace(search.Keyword))
        {
            var keyword = search.Keyword.Trim();
            query = query.Where(e => e.Name.Contains(keyword) || e.Venue.Contains(keyword) || e.City.Contains(keyword));
        }

        var total = await query.CountAsync();
        var page = Math.Clamp(search.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
        // Ongoing (closing first), upcoming (soonest first), finished (newest first)
        var items = await Cards(query
                .OrderBy(e => e.EndDate < today ? 2 : e.StartDate > today ? 1 : 0)
                .ThenBy(e => e.EndDate < today ? (DateOnly?)null : e.StartDate > today ? e.StartDate : e.EndDate)
                .ThenByDescending(e => e.EndDate).ThenByDescending(e => e.Id)
                .Skip((page - 1) * pageSize).Take(pageSize))
            .ToListAsync();
        await FillAsync(items, today);
        return new PagedResult<PublicExhibitionCardVm> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    /// <inheritdoc />
    public async Task<PublicExhibitionDetailsVm> GetDetailsAsync(long id, int page, int pageSize = 12)
    {
        var today = DateTimeHelper.Today;
        var query = _db.Exhibitions.AsNoTracking().Where(e => e.Id == id && e.CancelledAt == null);
        var card = await Cards(query).FirstOrDefaultAsync()
                   ?? throw new NotFoundException($"Exhibition {id} was not found.");
        await FillAsync([card], today);

        var shown = _db.ExhibitionEntries.AsNoTracking().WhereShown().Where(e => e.ExhibitionId == id);
        var paintings = _db.Submissions.AsNoTracking().WherePublic().Where(s => shown.Any(e => e.SubmissionId == s.Id));
        var paged = await ArtworkCatalogService.PageAsync(paintings, page, pageSize);
        return new PublicExhibitionDetailsVm
        {
            Exhibition = card,
            Organizer = await query.Select(e => e.Organizer).FirstOrDefaultAsync(),
            SoldCount = await shown.CountAsync(e => e.Status == EntryStatus.SOLD),
            Paintings = new PagedResult<ArtworkCardVm>
            {
                Items = await ArtworkShows.WithShowsAsync(_db, paged.Items, today, id),
                Page = paged.Page, PageSize = paged.PageSize, TotalCount = paged.TotalCount,
            },
        };
    }

    /// <inheritdoc />
    public async Task<HomeFiguresVm> GetFiguresAsync()
        => new(
            await _db.Submissions.WherePublic().CountAsync(),
            await _db.Competitions.CountAsync(c => c.Status == CompetitionStatus.GRADED),
            await _db.Exhibitions.CountAsync(e => e.CancelledAt == null),
            await _db.Submissions.WherePublic().WhereSale(ArtworkSaleFilter.Sold, DateTimeHelper.Today).CountAsync());

    /// <summary>Columns of a card (status and picture are filled in by <see cref="FillAsync"/>).</summary>
    private static IQueryable<PublicExhibitionCardVm> Cards(IQueryable<Exhibition> query)
        => query.Select(e => new PublicExhibitionCardVm
        {
            Id = e.Id, Name = e.Name, Description = e.Description, Venue = e.Venue, City = e.City,
            StartDate = e.StartDate, EndDate = e.EndDate,
            PaintingCount = e.Entries.Count(x => x.Status == EntryStatus.ACCEPTED || x.Status == EntryStatus.SOLD
                                                 || x.Status == EntryStatus.UNSOLD),
        });

    /// <summary>Status for today and the picture: the best placed public painting of the exhibition.</summary>
    private async Task FillAsync(IReadOnlyList<PublicExhibitionCardVm> cards, DateOnly today)
    {
        var ids = cards.Select(c => c.Id).ToList();
        var covers = await _db.Submissions.AsNoTracking().WherePublic().Where(s => s.ThumbnailPath != null)
            .SelectMany(s => s.ExhibitionEntries
                .Where(e => ids.Contains(e.ExhibitionId)
                            && (e.Status == EntryStatus.ACCEPTED || e.Status == EntryStatus.SOLD || e.Status == EntryStatus.UNSOLD))
                .Select(e => new
                {
                    e.ExhibitionId, e.SubmissionId, Rank = s.AwardIssued != null ? s.AwardIssued.CompetitionAward.Rank : int.MaxValue,
                }))
            .ToListAsync();
        foreach (var card in cards)
        {
            card.Status = CompetitionStatusResolver.ResolveExhibition(card.StartDate, card.EndDate, null, today);
            card.CoverSubmissionId = covers.Where(c => c.ExhibitionId == card.Id)
                .OrderBy(c => c.Rank).ThenBy(c => c.SubmissionId).Select(c => (long?)c.SubmissionId).FirstOrDefault();
        }
    }
}
