namespace InstituteOfFineArts.Web.ViewModels.Admin.Demo;

/// <summary>Page of the demo clock.</summary>
/// <param name="Today">Date the site works with</param>
/// <param name="DaysAhead">Days ahead of the real date (0 = real time)</param>
/// <param name="NextDay">What happens when the next day begins</param>
public record DemoClockVm(DateOnly Today, int DaysAhead, IReadOnlyList<DemoEventVm> NextDay);

/// <summary>One thing the next day brings, e.g. "Lunar New Year 2027" – "opens for entries".</summary>
public record DemoEventVm(string Name, string What);
