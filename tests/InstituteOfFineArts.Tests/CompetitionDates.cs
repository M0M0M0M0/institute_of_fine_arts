namespace InstituteOfFineArts.Tests;

/// <summary>Days of the tests as the moments of a competition (Helpers/CompetitionTime).</summary>
internal static class CompetitionDates
{
    /// <summary>00:00 of the day: when something begins without a chosen time.</summary>
    public static DateTime Opens(this DateOnly day) => day.ToDateTime(TimeOnly.MinValue);

    /// <summary>23:59:59 of the day: when something ends without a chosen time.</summary>
    public static DateTime Closes(this DateOnly day) => day.ToDateTime(new TimeOnly(23, 59, 59));

    /// <summary>"Now" during the day.</summary>
    public static DateTime Noon(this DateOnly day) => day.ToDateTime(new TimeOnly(12, 0));

    /// <summary>"Now" during the day, null stays null.</summary>
    public static DateTime? Noon(this DateOnly? day) => day?.Noon();

    /// <summary>A time on the day of a moment.</summary>
    public static DateTime At(this DateTime moment, TimeOnly time) => moment.Date + time.ToTimeSpan();

    /// <summary>The day of a moment, for the date fields of the form.</summary>
    public static DateOnly Day(this DateTime moment) => DateOnly.FromDateTime(moment);
}
