using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Public;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Public paintings and what the public may know about their exhibitions (BR-20, BR-56), shared by the gallery and the
/// exhibition pages. Only accepted, sold and unsold entries of exhibitions that were not cancelled count: a proposal that
/// is waiting, rejected or withdrawn is never shown.
/// </summary>
public static class ArtworkShows
{
    /// <summary>Public paintings (BR-20, same rule as SubmissionImagePolicy.IsPublic): BEST or awarded, competition GRADED.</summary>
    public static IQueryable<Submission> WherePublic(this IQueryable<Submission> query)
        => query.Where(s => s.Competition.Status == CompetitionStatus.GRADED
                            && ((s.Evaluation != null && s.Evaluation.Rating == Rating.BEST) || s.AwardIssued != null));

    /// <summary>Entries the public may know about: hung (or to be hung) at an exhibition that was not cancelled.</summary>
    public static IQueryable<ExhibitionEntry> WhereShown(this IQueryable<ExhibitionEntry> query)
        => query.Where(e => e.Exhibition.CancelledAt == null
                            && (e.Status == EntryStatus.ACCEPTED || e.Status == EntryStatus.SOLD || e.Status == EntryStatus.UNSOLD));

    /// <summary>Paintings for sale now, or sold; no filter when <paramref name="sale"/> is null.</summary>
    /// <param name="query">Paintings to filter</param>
    /// <param name="sale">For sale or sold</param>
    /// <param name="today">Current date in the institute time zone</param>
    public static IQueryable<Submission> WhereSale(this IQueryable<Submission> query, ArtworkSaleFilter? sale, DateOnly today)
        => sale switch
        {
            ArtworkSaleFilter.ForSale => query.Where(s =>
                s.ExhibitionEntries.Any(e => e.Status == EntryStatus.ACCEPTED && e.AskingPrice != null
                                             && e.Exhibition.CancelledAt == null && e.Exhibition.EndDate >= today)
                && !s.ExhibitionEntries.Any(e => e.Status == EntryStatus.SOLD)),
            ArtworkSaleFilter.Sold => query.Where(s => s.ExhibitionEntries.Any(e => e.Status == EntryStatus.SOLD)),
            _ => query,
        };

    /// <summary>
    /// Exhibitions of the given paintings. For each painting the one that matters most comes first: where it was sold,
    /// then where it hangs now, then the next one, then the past ones (newest first).
    /// </summary>
    /// <param name="db">Database</param>
    /// <param name="submissionIds">Paintings</param>
    /// <param name="today">Current date in the institute time zone</param>
    public static async Task<IReadOnlyDictionary<long, List<ArtworkShowVm>>> LoadAsync(AppDbContext db, IReadOnlyCollection<long> submissionIds,
        DateOnly today)
    {
        if (submissionIds.Count == 0)
        {
            return new Dictionary<long, List<ArtworkShowVm>>();
        }
        var rows = await db.ExhibitionEntries.AsNoTracking().WhereShown()
            .Where(e => submissionIds.Contains(e.SubmissionId))
            .Select(e => new
            {
                e.SubmissionId, e.ExhibitionId, e.Exhibition.Name, e.Exhibition.Venue, e.Exhibition.City, e.Exhibition.StartDate,
                e.Exhibition.EndDate, e.Status, e.AskingPrice, e.SoldPrice, e.SoldDate,
            })
            .ToListAsync();
        return rows
            .GroupBy(r => r.SubmissionId)
            .ToDictionary(g => g.Key, g =>
            {
                // A sold painting is no longer for sale anywhere
                var sold = g.Any(r => r.Status == EntryStatus.SOLD);
                return g.Select(r =>
                    {
                        var status = CompetitionStatusResolver.ResolveExhibition(r.StartDate, r.EndDate, null, today);
                        var state = r.Status == EntryStatus.SOLD ? ArtworkSaleState.Sold
                            : r.Status == EntryStatus.UNSOLD || status == ExhibitionStatus.FINISHED ? ArtworkSaleState.Past
                            : r.AskingPrice != null && !sold ? ArtworkSaleState.ForSale
                            : ArtworkSaleState.OnDisplay;
                        var price = state switch
                        {
                            ArtworkSaleState.Sold => r.SoldPrice,
                            ArtworkSaleState.ForSale => r.AskingPrice,
                            _ => null,
                        };
                        return new ArtworkShowVm(r.ExhibitionId, r.Name, r.Venue, r.City, r.StartDate, r.EndDate, status, state, price,
                            state == ArtworkSaleState.Sold ? r.SoldDate : null);
                    })
                    .OrderBy(s => s.State == ArtworkSaleState.Sold ? 0 : s.State == ArtworkSaleState.Past ? 3
                        : s.ExhibitionStatus == ExhibitionStatus.ONGOING ? 1 : 2)
                    .ThenBy(s => s.State == ArtworkSaleState.Past ? -s.EndDate.DayNumber : s.StartDate.DayNumber)
                    .ToList();
            });
    }

    /// <summary>The cards with the exhibition that matters most (or the one of <paramref name="exhibitionId"/>).</summary>
    public static async Task<IReadOnlyList<ArtworkCardVm>> WithShowsAsync(AppDbContext db, IReadOnlyList<ArtworkCardVm> cards, DateOnly today,
        long? exhibitionId = null)
    {
        var shows = await LoadAsync(db, cards.Select(c => c.SubmissionId).ToList(), today);
        return cards.Select(c => shows.TryGetValue(c.SubmissionId, out var list)
                ? c with { Show = exhibitionId == null ? list[0] : list.FirstOrDefault(s => s.ExhibitionId == exhibitionId) }
                : c)
            .ToList();
    }
}
