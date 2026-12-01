using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Staff.Controllers;

/// <summary>
/// Staff – picture for a competition or exhibition description (BR-50), e.g. a sponsor's logo: POST /staff/content-images,
/// called by the rich text editor before the form is saved. A picture no text shows is deleted later (IContentImageService).
/// </summary>
[Route("staff/content-images")]
public class ContentImagesController : StaffBaseController
{
    /// <summary>Stores the picture.</summary>
    private readonly IFileStorageService _storage;

    /// <summary>Receives the storage service through Dependency Injection.</summary>
    public ContentImagesController(IFileStorageService storage)
    {
        _storage = storage;
    }

    /// <summary>Stores the picture and returns its address, or 400 with the reason.</summary>
    /// <param name="file">JPG, PNG or WebP, at most 10 MB</param>
    [HttpPost("")]
    public async Task<IActionResult> Upload(IFormFile? file)
    {
        if (file == null)
        {
            return BadRequest(new { message = ImageValidator.MissingMessage });
        }
        try
        {
            return Json(new { location = RichText.ContentImageUrl + await _storage.SaveContentImageAsync(file) });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
