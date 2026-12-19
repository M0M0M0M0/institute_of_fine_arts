using InstituteOfFineArts.Web.Helpers;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>Prize values on the pages: no "$0.00" for an award without money.</summary>
public class PrizeTextTests
{
    [Fact]
    public void Cell_AmountOrDash()
    {
        Assert.Equal("$1,200.50", PrizeText.Cell(1200.5m));
        Assert.Equal("–", PrizeText.Cell(0m));
    }

    [Fact]
    public void Inline_AmountWithItsText_OrNothing()
    {
        Assert.Equal(", $200.00", PrizeText.Inline(200m, before: ", "));
        Assert.Equal(" ($200.00)", PrizeText.Inline(200m, before: " (", after: ")"));
        Assert.Equal(string.Empty, PrizeText.Inline(0m, before: ", "));
        Assert.Equal(string.Empty, PrizeText.Inline(null, before: ", "));
    }
}
