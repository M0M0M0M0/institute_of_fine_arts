using System.Globalization;

namespace InstituteOfFineArts.Web.Helpers;

/// <summary>
/// Dates of a competition's timeline with their time of day (BR-06, BR-29). The time is optional on the form: without it
/// a date that begins something (announced, submissions open, grading starts, results) counts from 00:00 of its day, and
/// one that ends something (submissions close, grading ends) until 23:59:59.
/// </summary>
public static class CompetitionTime
{
    /// <summary>Last moment of a day.</summary>
    private static readonly TimeOnly DayEnd = new(23, 59, 59);

    /// <summary>The moment something begins: the chosen time, or 00:00.</summary>
    public static DateTime From(DateOnly date, TimeOnly? time) => date.ToDateTime(Minute(time ?? TimeOnly.MinValue));

    /// <summary>The moment something ends: the chosen time, or 23:59:59. 23:59 means the whole minute, so the end of the day.</summary>
    public static DateTime Until(DateOnly date, TimeOnly? time)
        => date.ToDateTime(time is { } t && Minute(t) != new TimeOnly(23, 59) ? Minute(t) : DayEnd);

    /// <summary>Time shown in the form: empty when it is the one used without a time.</summary>
    public static TimeOnly? Chosen(DateTime value, bool ends)
        => value == (ends ? Until(DateOnly.FromDateTime(value), null) : value.Date) ? null : Minute(TimeOnly.FromDateTime(value));

    /// <summary>"21 Dec 2026", with the time when it is not 00:00: "21 Dec 2026, 16:30".</summary>
    public static string Start(DateTime value) => value.TimeOfDay == TimeSpan.Zero ? Day(value) : Full(value);

    /// <summary>An end always shows its time: "21 Dec 2026, 23:59".</summary>
    public static string End(DateTime value) => Full(value);

    /// <summary>Short form for lists: an end at 23:59 is written as its day only.</summary>
    public static string ShortEnd(DateTime value) => TimeOnly.FromDateTime(value) >= new TimeOnly(23, 59) ? Day(value) : Full(value);

    /// <summary>"21 Dec 2026 – 30 Dec 2026", with the times that were chosen.</summary>
    public static string Period(DateTime start, DateTime end) => $"{Start(start)} – {ShortEnd(end)}";

    /// <summary>Days left until the deadline in words: "3 days left", or on the last day "closes today at 16:30".</summary>
    public static string Left(DateTime end, DateTime now)
    {
        var days = (end.Date - now.Date).Days;
        return days <= 0 ? $"closes today at {end.ToString("HH:mm", CultureInfo.InvariantCulture)}" : days == 1 ? "1 day left" : $"{days} days left";
    }

    private static string Day(DateTime value) => value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    private static string Full(DateTime value) => value.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Times are chosen to the minute.</summary>
    private static TimeOnly Minute(TimeOnly time) => new(time.Hour, time.Minute);
}
