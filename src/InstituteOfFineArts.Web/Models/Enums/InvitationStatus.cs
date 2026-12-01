namespace InstituteOfFineArts.Web.Models.Enums;

/// <summary>Status of an invitation to put a painting in an exhibition (stored as text).</summary>
public enum InvitationStatus
{
    /// <summary>Waiting for the student's answer</summary>
    PENDING,

    /// <summary>The student agreed and gave a price: the painting is in the exhibition</summary>
    ACCEPTED,

    /// <summary>The student refused</summary>
    DECLINED,

    /// <summary>Taken back by staff, or the exhibition was cancelled</summary>
    WITHDRAWN,

    /// <summary>Not answered in time</summary>
    EXPIRED
}
