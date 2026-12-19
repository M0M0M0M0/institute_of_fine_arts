namespace InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

/// <summary>
/// One milestone of the staff on the competition create / edit form (BR-29): workshop, award ceremony… Information only.
/// </summary>
public class CompetitionMilestoneRowVm
{
    /// <summary>Id of an existing milestone (0 = new row).</summary>
    public long Id { get; set; }

    /// <summary>Day.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Optional time, 00:00 without one.</summary>
    public TimeOnly? Time { get; set; }

    /// <summary>Day and time, null without a day.</summary>
    public DateTime? Moment => Date is { } date ? Helpers.CompetitionTime.From(date, Time) : null;

    /// <summary>Short title, e.g. "Award ceremony".</summary>
    public string? Title { get; set; }

    /// <summary>What happens that day (optional).</summary>
    public string? Content { get; set; }

    /// <summary>
    /// Set when the row was dragged: the number of the fixed date it was put after (-1 = before the first). Its date must then
    /// fit there; without it the row goes to the place of its date.
    /// </summary>
    public int? Place { get; set; }

    /// <summary>True when the user removed an existing milestone from the form.</summary>
    public bool Remove { get; set; }

    /// <summary>True for a new row with nothing typed in.</summary>
    public bool IsBlank => Id == 0 && Date == null && Time == null && string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Content);
}
