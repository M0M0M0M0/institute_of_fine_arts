using System.Globalization;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>How the prize value of an award is written on the pages. An award without money (value 0) shows no amount (BR-09).</summary>
public static class PrizeText
{
    /// <summary>Cell of a table: "$1,200.00", or "–" without money.</summary>
    /// <param name="value">Prize value in USD</param>
    public static string Cell(decimal value) => value > 0 ? value.ToString("$#,##0.00", CultureInfo.InvariantCulture) : "–";

    /// <summary>Inside a sentence: the amount with the text around it, or nothing at all without money.</summary>
    /// <param name="value">Prize value in USD, null without an award</param>
    /// <param name="before">Text in front of the amount</param>
    /// <param name="after">Text behind the amount</param>
    public static string Inline(decimal? value, string before = "", string after = "")
        => value is > 0 ? before + Cell(value.Value) + after : string.Empty;
}
