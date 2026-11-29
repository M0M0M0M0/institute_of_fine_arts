namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Draws the institute's name over publicly shown paintings (F-M13-02), in memory, so the stored files never change.
/// </summary>
public interface IWatermarkService
{
    /// <summary>
    /// Reads a JPEG from <paramref name="source"/> and returns a new JPEG of the same size (EXIF rotation applied)
    /// with "Institute of Fine Arts" drawn semi-transparently across it, or null when the image cannot be decoded.
    /// </summary>
    /// <param name="source">Stored JPEG (read to the end; not disposed)</param>
    Task<byte[]?> ApplyAsync(Stream source);

    /// <summary>
    /// The watermarked copy of the stored file <paramref name="key"/>, made once and then kept in memory (stored files
    /// never change); <paramref name="open"/> opens the original only when no copy is kept. Null when the file is
    /// missing or cannot be decoded.
    /// </summary>
    /// <param name="key">Stored relative path of the original</param>
    /// <param name="open">Opens the original (null when it is not on disk)</param>
    Task<byte[]?> GetOrApplyAsync(string key, Func<Stream?> open);
}
