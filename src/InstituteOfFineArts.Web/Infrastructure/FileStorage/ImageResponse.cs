using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Infrastructure.FileStorage;

/// <summary>
/// The response for a stored picture, shared by the web (FilesController) and the mobile API
/// (SubmissionImagesApiController): the file itself, streamed, or a watermarked JPEG when the viewer may only see a
/// marked copy (F-M13-02, built once and cached by IWatermarkService). With a download name the browser shows
/// "Save as". Who may see what is decided before, by IImageAccessService; the caller sets its own cache headers.
/// </summary>
public static class ImageResponse
{
    /// <summary>Content type of watermarked copies and of files stored before the type was recorded.</summary>
    public const string JpegContentType = "image/jpeg";

    /// <summary>
    /// The file (or its watermarked copy) of <paramref name="image"/>, or null when the file is not on disk or cannot
    /// be decoded for the watermark – an undecodable file is never sent without the watermark.
    /// </summary>
    public static async Task<IActionResult?> CreateAsync(ControllerBase controller, ImageFile image,
        IFileStorageService storage, IWatermarkService watermark)
    {
        if (image.Watermark)
        {
            var marked = await watermark.GetOrApplyAsync(image.RelativePath, () => storage.OpenRead(image.RelativePath));
            if (marked == null)
            {
                return null;
            }
            return image.DownloadName == null
                ? controller.File(marked, JpegContentType)
                : controller.File(marked, JpegContentType, image.DownloadName);
        }

        // File(...) disposes the stream after sending
        var stream = storage.OpenRead(image.RelativePath);
        if (stream == null)
        {
            return null;
        }
        var type = image.ContentType ?? JpegContentType;
        return image.DownloadName == null
            ? controller.File(stream, type)
            : controller.File(stream, type, image.DownloadName);
    }
}
