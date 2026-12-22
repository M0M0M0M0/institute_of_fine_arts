using System.Text;
using InstituteOfFineArts.Web.Helpers;
using SkiaSharp;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>NFR-04: the place and device a phone hides in a photo never reach the disk; the picture itself is unchanged.</summary>
public class ImageMetadataTests
{
    private const string Secret = "GPS 10.7769 106.7009";

    /// <summary>JPEG: EXIF, IPTC, comments and data after the picture go; every pixel stays.</summary>
    [Fact]
    public void Jpeg_HiddenDataRemoved_PixelsKept()
    {
        var clean = TestImages.Create(64, 40);
        byte[] dirty = [.. clean[..2], .. Segment(0xE1, "Exif\0\0" + Secret), .. Segment(0xED, Secret), .. Segment(0xFE, Secret), .. clean[2..], .. Encoding.ASCII.GetBytes(Secret)];

        var result = ImageMetadata.Strip(dirty);

        Assert.Contains(Secret, Encoding.ASCII.GetString(dirty));
        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(result));
        Assert.Equal(Pixels(clean), Pixels(result));
    }

    /// <summary>A photo taken upright keeps its rotation, and only that.</summary>
    [Theory]
    [InlineData(6)]
    [InlineData(3)]
    public void Jpeg_KeepsRotation(byte origin)
    {
        var clean = TestImages.Create(64, 40);
        byte[] exif = [.. "Exif\0\0"u8, .. "MM"u8, 0, 42, 0, 0, 0, 8, 0, 1, 1, 0x12, 0, 3, 0, 0, 0, 1, 0, origin, 0, 0, 0, 0, 0, 0, .. Encoding.ASCII.GetBytes(Secret)];
        byte[] dirty = [.. clean[..2], 0xFF, 0xE1, 0, (byte)(exif.Length + 2), .. exif, .. clean[2..]];

        var result = ImageMetadata.Strip(dirty);

        using var codec = SKCodec.Create(new MemoryStream(result));
        Assert.Equal(origin, (byte)codec.EncodedOrigin);
        Assert.DoesNotContain("GPS", Encoding.ASCII.GetString(result));
    }

    /// <summary>PNG texts and WebP EXIF chunks go; both still open.</summary>
    [Fact]
    public void PngAndWebp_HiddenDataRemoved()
    {
        var png = TestImages.Create(32, 32, SKEncodedImageFormat.Png);
        byte[] text = [0, 0, 0, (byte)Secret.Length, .. "tEXt"u8, .. Encoding.ASCII.GetBytes(Secret), 0, 0, 0, 0];
        var iend = png.Length - 12;
        var webp = TestImages.Create(32, 32, SKEncodedImageFormat.Webp);
        byte[] exif = [.. "EXIF"u8, (byte)Secret.Length, 0, 0, 0, .. Encoding.ASCII.GetBytes(Secret)];

        foreach (var (original, dirty) in new[] { (png, (byte[])[.. png[..iend], .. text, .. png[iend..]]), (webp, [.. webp, .. exif]) })
        {
            var result = ImageMetadata.Strip(dirty);
            Assert.Equal(original, result);
        }
    }

    /// <summary>Clean pictures come out byte for byte the same; a cut-off file does not crash.</summary>
    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void CleanOrDamagedFiles(SKEncodedImageFormat format)
    {
        var image = TestImages.Create(50, 50, format);
        Assert.Equal(image, ImageMetadata.Strip(image));
        for (var length = 0; length < image.Length; length += 7) ImageMetadata.Strip(image[..length]);
    }

    private static byte[] Segment(byte type, string text) => [0xFF, type, 0, (byte)(text.Length + 2), .. Encoding.ASCII.GetBytes(text)];

    private static byte[] Pixels(byte[] file)
    {
        using var bitmap = SKBitmap.Decode(file);
        return bitmap.Bytes;
    }
}
