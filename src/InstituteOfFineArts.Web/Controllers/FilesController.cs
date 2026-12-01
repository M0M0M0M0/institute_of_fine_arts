using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.FileStorage;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Infrastructure.Api;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Controllers;

/// <summary>
/// Streams stored images (task BE1-04). Images live outside wwwroot, so every request passes here and
/// the viewing rules (BR-20) are checked first:
/// GET /files/submissions/{id}               – image shown in a page
/// GET /files/submissions/{id}?download=true – original file with its name (staff, admin, judges after the deadline, owner)
/// GET /files/submissions/{id}/thumb         – small version for lists and galleries
/// GET /files/submission-images/{id}         – one picture of an entry (BR-18; + /thumb, ?download=true), same rules
/// GET /files/competitions/{id}/cover        – competition cover (public)
/// GET /files/content/{name}                 – picture in a competition / exhibition description (public, BR-50)
/// A missing image and an image the user may not see both return 404, so ids of private entries are not revealed.
/// Viewers other than the owner, STAFF, TEACHER and ADMIN receive a copy watermarked in memory (F-M13-02);
/// the stored file never changes.
/// </summary>
[AllowAnonymous]
// CORS: the mobile app running in a browser (Flutter web) loads public pictures from here. Only the cookie sees
// private images, and the CORS policy sends no credentials, so another site still only gets public images.
[EnableCors(ApiSetup.CorsPolicy)]
[Route("files")]
public class FilesController : Controller
{
    /// <summary>Content type of thumbnails, watermarked copies and older entries.</summary>

    /// <summary>Finds images and checks permissions.</summary>
    private readonly IImageAccessService _access;

    /// <summary>Opens stored files.</summary>
    private readonly IFileStorageService _storage;

    /// <summary>Draws the institute watermark on public images (F-M13-02).</summary>
    private readonly IWatermarkService _watermark;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public FilesController(IImageAccessService access, IFileStorageService storage, IWatermarkService watermark)
    {
        _access = access;
        _storage = storage;
        _watermark = watermark;
    }

    /// <summary>Image of a submission (or the original as a download).</summary>
    /// <param name="id">Submission id</param>
    /// <param name="download">True to download the original file</param>
    [HttpGet("submissions/{id:long}")]
    [AuditView]
    public async Task<IActionResult> Submission(long id, bool download = false)
        => await ServeAsync(await _access.GetSubmissionImageAsync(id, User, thumbnail: false, download));

    /// <summary>Thumbnail of a submission.</summary>
    /// <param name="id">Submission id</param>
    [HttpGet("submissions/{id:long}/thumb")]
    public async Task<IActionResult> Thumbnail(long id)
        => await ServeAsync(await _access.GetSubmissionImageAsync(id, User, thumbnail: true, download: false));

    /// <summary>One picture of an entry (or the original as a download).</summary>
    /// <param name="id">submission_image id</param>
    /// <param name="download">True to download the original file</param>
    [HttpGet("submission-images/{id:long}")]
    [AuditView]
    public async Task<IActionResult> Picture(long id, bool download = false)
        => await ServeAsync(await _access.GetPictureAsync(id, User, thumbnail: false, download));

    /// <summary>Thumbnail of one picture of an entry.</summary>
    /// <param name="id">submission_image id</param>
    [HttpGet("submission-images/{id:long}/thumb")]
    public async Task<IActionResult> PictureThumbnail(long id)
        => await ServeAsync(await _access.GetPictureAsync(id, User, thumbnail: true, download: false));

    /// <summary>Cover image of a competition.</summary>
    /// <param name="id">Competition id</param>
    [HttpGet("competitions/{id:long}/cover")]
    public async Task<IActionResult> Cover(long id)
        => await ServeAsync(await _access.GetCompetitionCoverAsync(id, User));

    /// <summary>
    /// Picture put in a description by the staff. The name is a random Guid and the file never changes, so any cache may
    /// keep it.
    /// </summary>
    /// <param name="name">File name</param>
    [HttpGet("content/{name}")]
    public IActionResult ContentImage(string name)
    {
        var stream = RichText.IsContentImageName(name) ? _storage.OpenRead(_storage.ContentImagePath(name)) : null;
        if (stream == null)
        {
            return NotFound();
        }
        Response.Headers.CacheControl = "public, max-age=604800";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, ImageValidator.ContentTypeOf(name));
    }

    /// <summary>
    /// Streams the file (or its watermarked copy, ImageResponse), or 404 when not allowed / not on disk.
    /// </summary>
    private async Task<IActionResult> ServeAsync(ImageFile? image)
    {
        if (image == null)
        {
            return NotFound();
        }

        // The same URL returns the original to the owner / staff and a watermarked copy to everyone else (F-M13-02),
        // so no shared cache may keep it: only the viewer's own browser, and it must not reuse it after log in / log out
        Response.Headers.CacheControl = image.IsPublic ? "private, max-age=3600" : "private, max-age=300";
        Response.Headers.Vary = "Cookie";
        Response.Headers.XContentTypeOptions = "nosniff";
        return await ImageResponse.CreateAsync(this, image, _storage, _watermark) ?? NotFound();
    }
}
