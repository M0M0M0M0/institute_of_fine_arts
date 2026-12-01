using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>Deletes description pictures nothing shows any more (run once a day by the content image job).</summary>
public class ContentImageService : IContentImageService
{
    /// <summary>A picture younger than this is kept: its form may not be saved yet.</summary>
    public static readonly TimeSpan MinAge = TimeSpan.FromDays(7);

    private readonly AppDbContext _db;
    private readonly IFileStorageService _storage;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ContentImageService(AppDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    /// <inheritdoc />
    public async Task<int> CleanUpAsync(CancellationToken cancellationToken = default)
    {
        var old = _storage.OldContentImages(DateTime.UtcNow - MinAge);
        if (old.Count == 0)
        {
            return 0;
        }
        const string link = RichText.ContentImageUrl;
        var competitions = await _db.Competitions.AsNoTracking()
            .Where(c => c.Description!.Contains(link) || c.Rules!.Contains(link))
            .Select(c => new { c.Description, c.Rules }).ToListAsync(cancellationToken);
        var exhibitions = await _db.Exhibitions.AsNoTracking()
            .Where(e => e.Description!.Contains(link)).Select(e => e.Description).ToListAsync(cancellationToken);
        var used = competitions.SelectMany(c => new[] { c.Description, c.Rules }).Concat(exhibitions)
            .SelectMany(RichText.ContentImages).ToHashSet();
        var unused = old.Where(name => !used.Contains(name)).ToList();
        _storage.Delete(unused.Select(_storage.ContentImagePath).ToArray());
        return unused.Count;
    }
}
