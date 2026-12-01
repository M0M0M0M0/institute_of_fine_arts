namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>Pictures put in descriptions with the rich text editor (BR-50).</summary>
public interface IContentImageService
{
    /// <summary>
    /// Deletes the pictures no description shows any more: removed from the text, uploaded but never saved, or their
    /// competition / exhibition was deleted. Only pictures older than a week, so a form still open keeps its pictures.
    /// Returns how many were deleted.
    /// </summary>
    /// <param name="cancellationToken">Cancelled when the application shuts down</param>
    Task<int> CleanUpAsync(CancellationToken cancellationToken = default);
}
