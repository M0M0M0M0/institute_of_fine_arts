using InstituteOfFineArts.Web.Exceptions;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// Optimistic concurrency token for the app's "rowVersion" fields and the web grading form (review B2, C4). The records
/// edited this way (exhibition, exhibition entry, judge evaluation, issued award) have a SQL Server rowversion column:
/// the token is its value in hex, so two changes in the same second still give different tokens. An app that sends an
/// older token, or none, gets 409 instead of silently overwriting someone else's change; and because EF Core also checks the column
/// when saving, a change made between this check and the save fails too (ConcurrencyException → 409).
/// </summary>
/// <remarks>
/// Without a rowversion value (the InMemory database of the unit tests) the token falls back to the last change time
/// (UpdatedAt, else CreatedAt) in whole seconds.
/// </remarks>
public static class RowVersion
{
    /// <summary>Token of a record with the rowversion <paramref name="version"/>, last changed at <paramref name="updatedAt"/> (or created at <paramref name="createdAt"/>).</summary>
    public static string Of(byte[]? version, DateTime createdAt, DateTime? updatedAt)
    {
        if (version is { Length: > 0 })
        {
            return Convert.ToHexString(version);
        }

        // Whole seconds: the columns keep no fractions (HasPrecision(0)), so a value just saved and the same value
        // read back later give the same token
        var t = (updatedAt ?? createdAt).Ticks;
        return (t - t % TimeSpan.TicksPerSecond).ToString();
    }

    /// <summary>True only when the client sent the current token (a missing token is refused: edits must say what they are based on).</summary>
    public static bool Matches(string? clientValue, byte[]? version, DateTime createdAt, DateTime? updatedAt)
        => !string.IsNullOrWhiteSpace(clientValue)
           && string.Equals(clientValue.Trim(), Of(version, createdAt, updatedAt), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Web forms (BR-52): refuses a form opened before someone else's change. null = the caller checked already
    /// (the API compares the token itself).
    /// </summary>
    /// <param name="formValue">Token the page was opened with (hidden field)</param>
    /// <param name="version">Current rowversion of the record</param>
    /// <param name="createdAt">Creation time (fallback token)</param>
    /// <param name="updatedAt">Last change time (fallback token)</param>
    public static void EnsureUnchanged(string? formValue, byte[]? version, DateTime createdAt, DateTime? updatedAt)
    {
        if (formValue != null && !Matches(formValue, version, createdAt, updatedAt))
        {
            throw new ConcurrencyException();
        }
    }
}
