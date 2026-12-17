using System.Globalization;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>How an asking price is written on the pages: "$1,200.00", or "Not for sale" for a painting shown only (BR-55).</summary>
public static class AskingPriceText
{
    /// <summary>Text shown when the painting is shown only.</summary>
    public const string NotForSale = "Not for sale";

    /// <summary>The asking price, or <see cref="NotForSale"/>.</summary>
    /// <param name="price">Asking price, null when the painting is not for sale</param>
    public static string Of(decimal? price) => price is { } p ? p.ToString("$#,##0.00", CultureInfo.InvariantCulture) : NotForSale;
}
