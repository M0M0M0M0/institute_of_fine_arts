using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>Weights left empty on the competition form (BR-26): the rest of the 100 % is shared equally between them.</summary>
public static class CriterionWeights
{
    /// <summary>Notice shown with the shares, to be checked before the form is saved.</summary>
    public const string SharedNotice = "Some criteria had no percentage, so the rest of the 100 % was shared equally between them. Check the weights, then save to confirm.";

    /// <summary>
    /// Fills the empty weights of the chosen criteria. Counted in hundredths of a percent, so the total is exactly 100 (three
    /// criteria: 33.34, 33.33, 33.33). Nothing is changed when no weight is empty or the weights entered leave too little.
    /// </summary>
    /// <param name="rows">Criteria rows of the form</param>
    /// <returns>True when weights were filled in</returns>
    public static bool ShareBlank(IReadOnlyCollection<CompetitionCriterionRowVm> rows)
    {
        var blank = rows.Where(r => r.CriterionId != 0 && r.Weight == null).ToList();
        var left = (int)decimal.Truncate((100m - rows.Sum(r => r.Weight ?? 0m)) * 100m);
        if (blank.Count == 0 || left < blank.Count)
        {
            return false;
        }
        var each = left / blank.Count;
        var extra = left % blank.Count;
        for (var i = 0; i < blank.Count; i++)
        {
            blank[i].Weight = (each + (i < extra ? 1 : 0)) / 100m;
        }
        return true;
    }
}
