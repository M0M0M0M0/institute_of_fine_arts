using InstituteOfFineArts.Web.Models.Enums;

namespace InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

/// <summary>
/// One milestone row of the competition create / edit form (timeline, BR-29). The submission period is the start and
/// end date of the form; these rows are the other dates, each with a type that tells what the system does on that day.
/// </summary>
public class CompetitionMilestoneRowVm
{
    /// <summary>Id of an existing milestone (0 = new row).</summary>
    public long Id { get; set; }

    /// <summary>What the milestone does.</summary>
    public MilestoneType Type { get; set; } = MilestoneType.OTHER;

    /// <summary>Day.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Short title, e.g. "Award ceremony"; only for OTHER, the other types have their own.</summary>
    public string? Title { get; set; }

    /// <summary>What happens that day (optional).</summary>
    public string? Content { get; set; }

    /// <summary>True when the user removed an existing milestone from the form.</summary>
    public bool Remove { get; set; }

    /// <summary>True for a new row with nothing typed in.</summary>
    public bool IsBlank => Id == 0 && Type == MilestoneType.OTHER && Date == null && string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Content);
}
