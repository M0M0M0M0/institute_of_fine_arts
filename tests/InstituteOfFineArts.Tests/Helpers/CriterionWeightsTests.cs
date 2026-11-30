using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>Empty weights of the criteria (BR-26, TC-M05-17): the rest of the 100 % is shared equally, the total is exactly 100.</summary>
public class CriterionWeightsTests
{
    private static List<CompetitionCriterionRowVm> Rows(params decimal?[] weights)
        => weights.Select((w, i) => new CompetitionCriterionRowVm { CriterionId = i + 1, Weight = w }).ToList();

    /// <summary>All empty, three (rounding), and the rest after the weights entered.</summary>
    [Theory]
    [InlineData(new double[] { -1, -1 }, new[] { 50.0, 50.0 })]
    [InlineData(new double[] { -1, -1, -1 }, new[] { 33.34, 33.33, 33.33 })]
    [InlineData(new double[] { 40, -1, -1 }, new[] { 40.0, 30.0, 30.0 })]
    [InlineData(new double[] { 99.5, -1 }, new[] { 99.5, 0.5 })]
    [InlineData(new double[] { -1 }, new[] { 100.0 })]
    public void Shared(double[] weights, double[] expected)
    {
        var rows = Rows(weights.Select(w => w < 0 ? (decimal?)null : (decimal)w).ToArray());
        Assert.True(CriterionWeights.ShareBlank(rows));
        Assert.Equal(expected.Select(x => (decimal?)x), rows.Select(r => r.Weight));
        Assert.Equal(100m, rows.Sum(r => r.Weight));
    }

    /// <summary>Nothing empty, or nothing left to share: unchanged (the service then refuses the form).</summary>
    [Fact]
    public void NotShared()
    {
        Assert.False(CriterionWeights.ShareBlank(Rows(60m, 40m)));
        var full = Rows(60m, 40m, null);
        Assert.False(CriterionWeights.ShareBlank(full));
        Assert.Null(full[2].Weight);
    }

    /// <summary>A row without a criterion is ignored.</summary>
    [Fact]
    public void BlankRow_Ignored()
    {
        var rows = Rows(null, null);
        rows.Add(new CompetitionCriterionRowVm());
        Assert.True(CriterionWeights.ShareBlank(rows));
        Assert.Equal([50m, 50m, null], rows.Select(r => r.Weight));
    }
}
