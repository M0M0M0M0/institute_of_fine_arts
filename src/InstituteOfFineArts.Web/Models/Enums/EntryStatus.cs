namespace InstituteOfFineArts.Web.Models.Enums;

/// <summary>
/// Status of a painting sent to an exhibition.
/// </summary>
/// <remarks>
/// Member names are UPPER CASE so they match the strings stored in the database (VARCHAR column + CHECK constraint)
/// and the role names used in [Authorize(Roles = "...")].
/// </remarks>
public enum EntryStatus
{
    /// <summary>Proposed by the student, waiting for staff approval</summary>
    PENDING,

    /// <summary>Accepted into the exhibition</summary>
    ACCEPTED,

    /// <summary>Rejected (with a reason)</summary>
    REJECTED,

    /// <summary>Sold</summary>
    SOLD,

    /// <summary>Exhibition finished without a sale</summary>
    UNSOLD,

    /// <summary>
    /// Taken out without a review decision (BR-43, review B14): the exhibition was cancelled, the painting was accepted
    /// at another exhibition held at the same time or sold elsewhere, or the exhibition started before staff reviewed
    /// the proposal. The reason is in exhibition_entry.reject_reason.
    /// </summary>
    WITHDRAWN
}
