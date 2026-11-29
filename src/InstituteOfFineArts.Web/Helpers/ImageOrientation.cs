using SkiaSharp;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// Turns a decoded picture upright according to its EXIF orientation (photos taken with a phone), shared by the
/// thumbnail and the watermark services. Re-encoding drops the EXIF tag the browser would otherwise apply.
/// </summary>
public static class ImageOrientation
{
    /// <summary>Quarter turns of an EXIF origin: 0, 90, 180 or 270 degrees (mirrored origins are rare and kept as they are).</summary>
    public static int DegreesOf(SKEncodedOrigin origin) => origin switch
    {
        SKEncodedOrigin.RightTop => 90,
        SKEncodedOrigin.BottomRight => 180,
        SKEncodedOrigin.LeftBottom => 270,
        _ => 0,
    };

    /// <summary>True when the picture has to be turned a quarter (width and height swap).</summary>
    public static bool SwapsSides(SKEncodedOrigin origin) => DegreesOf(origin) is 90 or 270;

    /// <summary>
    /// A rotated copy of <paramref name="source"/>, or null when it is already upright (use the source as it is:
    /// no copy is made, which matters for large pictures).
    /// </summary>
    public static SKBitmap? Rotated(SKBitmap source, SKEncodedOrigin origin)
    {
        var degrees = DegreesOf(origin);
        if (degrees == 0)
        {
            return null;
        }

        var swap = degrees != 180;
        var rotated = new SKBitmap(swap ? source.Height : source.Width, swap ? source.Width : source.Height);
        using var canvas = new SKCanvas(rotated);
        canvas.Translate(rotated.Width / 2f, rotated.Height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, SKSamplingOptions.Default);
        return rotated;
    }
}
