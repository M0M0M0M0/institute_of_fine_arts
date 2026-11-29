using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Services.Interfaces;
using SkiaSharp;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Creates thumbnails with SkiaSharp and writes them with File I/O.
/// </summary>
public class ThumbnailService : IThumbnailService
{
    /// <summary>JPEG quality of thumbnails (0–100).</summary>
    private const int Quality = 85;

    /// <inheritdoc />
    public async Task CreateAsync(string sourcePath, string targetPath, int width)
    {
        // 1. Decode the original at a reduced size (JPEG and WebP decode directly at 1/2, 1/4, 1/8: a large photo
        //    never takes its full size in memory), then turn it upright according to its EXIF orientation
        using var codec = SKCodec.Create(sourcePath)
            ?? throw new InvalidOperationException("The image could not be decoded.");
        var uprightWidth = ImageOrientation.SwapsSides(codec.EncodedOrigin) ? codec.Info.Height : codec.Info.Width;
        var scale = Math.Min(1f, 2f * width / uprightWidth); // twice the target, then a smooth resize
        var size = codec.GetScaledDimensions(scale);
        var info = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var decoded = new SKBitmap(info);
        var result = codec.GetPixels(info, decoded.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            // The codec cannot decode at that size: decode at full size (still within ImageValidator.MaxPixels)
            using var full = SKBitmap.Decode(codec) ?? throw new InvalidOperationException("The image could not be decoded.");
            await WriteAsync(full, codec.EncodedOrigin, targetPath, width);
            return;
        }
        await WriteAsync(decoded, codec.EncodedOrigin, targetPath, width);
    }

    /// <summary>Turns the decoded picture upright, scales it to <paramref name="width"/>, flattens on white, writes a JPEG.</summary>
    private static async Task WriteAsync(SKBitmap decoded, SKEncodedOrigin origin, string targetPath, int width)
    {
        using var rotated = ImageOrientation.Rotated(decoded, origin);
        var upright = rotated ?? decoded;

        // 2. Scale down to the target width, keeping the aspect ratio (never enlarge)
        var targetWidth = Math.Min(width, upright.Width);
        var targetHeight = Math.Max(1, (int)Math.Round(upright.Height * (double)targetWidth / upright.Width));
        using var resized = upright.Resize(new SKImageInfo(targetWidth, targetHeight),
                                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new InvalidOperationException("The image could not be resized.");

        // 3. Flatten on white (a transparent PNG / WebP would turn black in a JPEG), encode as JPEG and write it
        using var flat = new SKBitmap(resized.Width, resized.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using (var canvas = new SKCanvas(flat))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(resized, 0, 0);
        }
        using var image = SKImage.FromBitmap(flat);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, Quality);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        await using var output = new FileStream(targetPath, FileMode.Create, FileAccess.Write);
        data.SaveTo(output);
    }
}
