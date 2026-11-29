using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.Models.Entities;

/// <summary>
/// Domestic art exhibition (table exhibition).
/// </summary>
public class Exhibition : BaseEntity
{
    /// <summary>Exhibition name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description.</summary>
    public string? Description { get; set; }

    /// <summary>Venue.</summary>
    public string Venue { get; set; } = string.Empty;

    /// <summary>City / province.</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>Organizer.</summary>
    public string? Organizer { get; set; }

    /// <summary>Start date.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>End date.</summary>
    public DateOnly EndDate { get; set; }

    /// <summary>Status (derived from the dates – BR-42; CANCELLED once cancelled).</summary>
    public ExhibitionStatus Status { get; set; } = ExhibitionStatus.UPCOMING;

    /// <summary>When staff cancelled the exhibition (only before it starts, review B14); null = not cancelled.</summary>
    public DateTime? CancelledAt { get; set; }

    /// <summary>Why it was cancelled (required when cancelled, shown to the students whose paintings were withdrawn).</summary>
    public string? CancelReason { get; set; }

    /// <summary>SQL Server rowversion: a save based on an outdated copy fails instead of overwriting (review B2).</summary>
    public byte[]? RowVersion { get; set; }

    /// <summary>Id of the staff profile that created the exhibition (staff or manager).</summary>
    public long CreatedBy { get; set; }

    /// <summary>Staff member who created the exhibition.</summary>
    public StaffProfile CreatedByStaff { get; set; } = null!;

    /// <summary>Paintings sent to the exhibition.</summary>
    public ICollection<ExhibitionEntry> Entries { get; set; } = new List<ExhibitionEntry>();
}
