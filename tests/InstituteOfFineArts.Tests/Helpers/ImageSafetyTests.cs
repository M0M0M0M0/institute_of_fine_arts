using System.Buffers.Binary;
using System.Text;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Services.Implementations;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>
/// Pictures that could exhaust the server (review 26/11/2026, A6): a small file with a huge number of pixels is
/// refused before anything decodes it; thumbnails of large photos are decoded at a reduced size; a watermarked copy
/// is made once and then reused.
/// </summary>
public class ImageSafetyTests
{
    /// <summary>
    /// A valid PNG header announcing <paramref name="width"/>×<paramref name="height"/> px: a few dozen bytes that would
    /// need gigabytes to decode. Only the header is read by the validator.
    /// </summary>
    private static byte[] PngHeader(int width, int height)
    {
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 2; // RGB
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        WriteChunk(png, "IHDR", ihdr);
        WriteChunk(png, "IDAT", [0x78, 0x9C, 0x03, 0x00, 0x00, 0x00, 0x00, 0x01]);
        WriteChunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void WriteChunk(Stream s, string type, byte[] data)
    {
        Span<byte> len = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(len, data.Length);
        s.Write(len);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        s.Write(typeBytes);
        s.Write(data);
        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32([.. typeBytes, .. data]));
        s.Write(crc);
    }

    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }
        return ~crc;
    }

    /// <summary>A 30000×30000 px PNG (900 megapixels) is refused with a clear message; 8000×5000 is still fine.</summary>
    [Fact]
    public async Task HugePixelCount_Refused()
    {
        var huge = await ImageValidator.ValidateAsync(TestImages.AsFormFile(PngHeader(30000, 30000), "bomb.png", "image/png"), 10 * 1024 * 1024);
        Assert.False(huge.IsValid);
        Assert.Equal(ImageValidator.TooManyPixelsMessage(30000, 30000), huge.Error);

        var big = await ImageValidator.ValidateAsync(TestImages.AsFormFile(PngHeader(8000, 5000), "big.png", "image/png"), 10 * 1024 * 1024);
        Assert.True(big.IsValid, big.Error);
    }

    /// <summary>A large photo still gives a thumbnail of exactly the asked width, with the same proportions.</summary>
    [Fact]
    public async Task Thumbnail_OfLargePhoto_HasTheTargetSize()
    {
        var source = Path.Combine(Path.GetTempPath(), $"ifa-thumb-{Guid.NewGuid():N}.jpg");
        var target = Path.Combine(Path.GetTempPath(), $"ifa-thumb-{Guid.NewGuid():N}-t.jpg");
        await File.WriteAllBytesAsync(source, TestImages.Create(3000, 2000));
        try
        {
            await new ThumbnailService().CreateAsync(source, target, 400);

            using var thumb = SKBitmap.Decode(target);
            Assert.Equal(400, thumb.Width);
            Assert.Equal(267, thumb.Height);
        }
        finally
        {
            File.Delete(source);
            File.Delete(target);
        }
    }

    /// <summary>The watermarked copy of a stored file is made once; later requests reuse it without opening the file.</summary>
    [Fact]
    public async Task Watermark_MadeOnce_ThenReused()
    {
        var service = new WatermarkService(NullLogger<WatermarkService>.Instance);
        var key = $"submissions/test/{Guid.NewGuid():N}.jpg";
        var bytes = TestImages.Create(120, 80);
        var opened = 0;
        Stream Open()
        {
            opened++;
            return new MemoryStream(bytes);
        }

        var first = await service.GetOrApplyAsync(key, Open);
        var second = await service.GetOrApplyAsync(key, Open);

        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Equal(1, opened);
    }
}
