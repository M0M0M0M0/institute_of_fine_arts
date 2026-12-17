namespace InstituteOfFineArts.Web.Models.Enums;

/// <summary>
/// What the student allows for one of their paintings at exhibitions (BR-55, decided 14/12/2026). Set by the student on
/// the painting; staff add an offered painting to an exhibition directly, the others only by invitation (BR-51).
/// </summary>
public enum ExhibitionOffer
{
    /// <summary>Not offered (the default): the staff have to invite the student.</summary>
    NONE,

    /// <summary>The staff may show it at any exhibition, not for sale.</summary>
    DISPLAY,

    /// <summary>The staff may show it at any exhibition and sell it at the student's price.</summary>
    SALE,
}
