using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// Removes the hidden data of an uploaded picture before it is stored (NFR-04): a phone writes the place (GPS), the time
/// and the device into every photo, and anyone who can open the picture could read them. The pixels are not touched, so
/// there is no loss of quality; only the rotation of a JPEG is kept, because without it the photo would lie on its side.
/// </summary>
public static class ImageMetadata
{
    /// <summary>PNG chunks holding texts, times and EXIF data.</summary>
    private static readonly HashSet<string> PngPrivate = ["eXIf", "tEXt", "zTXt", "iTXt", "tIME"];

    /// <summary>The picture without its hidden data.</summary>
    /// <param name="image">A checked JPEG, PNG or WebP file (ImageValidator)</param>
    public static byte[] Strip(byte[] image)
    {
        if (image.Length < 12) return image;
        if (image[0] == 0xFF && image[1] == 0xD8) return StripJpeg(image);
        if (image[0] == 0x89 && image[1] == (byte)'P') return StripPng(image);
        return Ascii(image, 0) == "RIFF" && Ascii(image, 8) == "WEBP" ? StripWebp(image) : image;
    }

    /// <summary>
    /// JPEG: a list of segments (FF, type, length) and the compressed picture. Dropped: APP1 (EXIF, XMP), APP13 (IPTC),
    /// comments, the index of extra pictures, and everything after the end of the picture.
    /// </summary>
    private static byte[] StripJpeg(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 2);
        WriteOrientation(output, b);
        var i = 2;
        while (i + 4 <= b.Length && b[i] == 0xFF)
        {
            var type = b[i + 1];
            if (type == 0xFF) { i++; continue; }                            // fill byte
            if (type == 0xD9) { output.Write(b, i, 2); return output.ToArray(); }
            var end = i + 2 + BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(i + 2));
            if (end > b.Length) break;
            if (type == 0xDA)
            {
                // The compressed picture follows, up to the next real marker (FF 00 and FF D0–D7 belong to the data)
                while (end + 1 < b.Length && (b[end] != 0xFF || b[end + 1] is 0 or (>= 0xD0 and <= 0xD7))) end++;
                if (end + 1 >= b.Length) end = b.Length;
            }
            var extraPictures = type == 0xE2 && end - i >= 8 && Ascii(b, i + 4) == "MPF\0";
            if (type is not (0xE1 or 0xED or 0xFE) && !extraPictures) output.Write(b, i, end - i);
            i = end;
        }
        // Two last bytes left over, or a damaged file: keep the rest, decoders cope with it
        output.Write(b, i, b.Length - i);
        return output.ToArray();
    }

    /// <summary>Writes a small EXIF block with nothing but the rotation, when the photo has one.</summary>
    private static void WriteOrientation(Stream output, byte[] image)
    {
        using var data = SKData.CreateCopy(image);
        using var codec = SKCodec.Create(data);
        var origin = codec == null ? 1 : (int)codec.EncodedOrigin;
        if (origin is < 2 or > 8) return;
        output.Write([0xFF, 0xE1, 0, 34, .. "Exif\0\0"u8, .. "MM"u8, 0, 42, 0, 0, 0, 8,   // header, first directory at 8
            0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)origin, 0, 0,                     // one entry: orientation
            0, 0, 0, 0]);                                                                   // no further directory
    }

    /// <summary>PNG: a list of chunks (length, type, data, checksum) that ends with IEND.</summary>
    private static byte[] StripPng(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 8);
        var i = 8;
        while (i + 12 <= b.Length)
        {
            var size = 12L + BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i));
            if (i + size > b.Length) break;
            var type = Ascii(b, i + 4);
            if (!PngPrivate.Contains(type)) output.Write(b, i, (int)size);
            i += (int)size;
            if (type == "IEND") return output.ToArray();
        }
        output.Write(b, i, b.Length - i);
        return output.ToArray();
    }

    /// <summary>WebP: a RIFF list of chunks (type, length, data, padded to an even length).</summary>
    private static byte[] StripWebp(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 12);
        var i = 12;
        while (i + 8 <= b.Length)
        {
            long length = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i + 4));
            var size = (int)Math.Min(8 + length + (length & 1), b.Length - i);
            var type = Ascii(b, i);
            if (type is not ("EXIF" or "XMP "))
            {
                var at = (int)output.Position;
                output.Write(b, i, size);
                // The first chunk announces EXIF (8) and XMP (4): no longer true
                if (type == "VP8X" && size > 8) output.GetBuffer()[at + 8] &= 0xF3;
            }
            i += size;
        }
        var result = output.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4), (uint)(result.Length - 8));
        return result;
    }

    private static string Ascii(byte[] b, int at) => Encoding.ASCII.GetString(b, at, 4);
}
