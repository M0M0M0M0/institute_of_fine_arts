using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.Models.Entities;

/// <summary>
/// Staff ask a student to put a painting in an upcoming exhibition (table exhibition_invitation, BR-51). The student
/// agrees with a price – the painting is then accepted at once – or refuses.
/// </summary>
public class ExhibitionInvitation : BaseEntity
{
    /// <summary>Foreign key to the exhibition.</summary>
    public long ExhibitionId { get; set; }

    /// <summary>Foreign key to the painting (graded, not disqualified entry of a graded competition – BR-40).</summary>
    public long SubmissionId { get; set; }

    /// <summary>Id of the staff profile that invited.</summary>
    public long InvitedBy { get; set; }

    /// <summary>Message to the student (optional).</summary>
    public string? Message { get; set; }

    /// <summary>Last day to answer.</summary>
    public DateOnly RespondBy { get; set; }

    /// <summary>Status.</summary>
    public InvitationStatus Status { get; set; } = InvitationStatus.PENDING;

    /// <summary>When the student answered.</summary>
    public DateTime? RespondedAt { get; set; }

    /// <summary>Why the student refused (optional).</summary>
    public string? DeclineReason { get; set; }

    /// <summary>The entry made when the student agreed (null again when that entry is deleted).</summary>
    public long? EntryId { get; set; }

    /// <summary>SQL Server rowversion (review B2).</summary>
    public byte[]? RowVersion { get; set; }

    /// <summary>Exhibition.</summary>
    public Exhibition Exhibition { get; set; } = null!;

    /// <summary>Painting.</summary>
    public Submission Submission { get; set; } = null!;

    /// <summary>Inviting staff member.</summary>
    public StaffProfile InvitedByStaff { get; set; } = null!;

    /// <summary>Entry made when the student agreed.</summary>
    public ExhibitionEntry? Entry { get; set; }
}
