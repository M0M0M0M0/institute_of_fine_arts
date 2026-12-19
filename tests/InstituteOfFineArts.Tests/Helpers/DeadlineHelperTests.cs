using InstituteOfFineArts.Web.Helpers;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>
/// Shared deadline and date-range helpers used by the student, staff and evaluation pages (BR-06, BR-14, TC-M10-02).
/// </summary>
public class DeadlineHelperTests
{
    /// <summary>Without a time the deadline is 23:59:59 on the end date.</summary>
    [Fact]
    public void Deadline_WithoutTime_IsEndOfLastDay()
    {
        Assert.Equal(new DateTime(2026, 11, 14, 23, 59, 59), CompetitionTime.Until(new DateOnly(2026, 11, 14), null));
    }

    /// <summary>Submitting at 23:59:59 on the end date is on time; from 00:00 the next day it is late.</summary>
    [Fact]
    public void IsLateSubmission_Boundary()
    {
        var end = CompetitionTime.Until(new DateOnly(2026, 11, 14), null);
        Assert.False(CompetitionStatusResolver.IsLateSubmission(new DateTime(2026, 11, 14, 23, 59, 59), end));
        Assert.True(CompetitionStatusResolver.IsLateSubmission(new DateTime(2026, 11, 15, 0, 0, 0), end));
        Assert.False(CompetitionStatusResolver.IsLateSubmission(new DateTime(2026, 11, 1, 9, 0, 0), end));

        var chosen = CompetitionTime.Until(new DateOnly(2026, 11, 14), new TimeOnly(16, 30));
        Assert.False(CompetitionStatusResolver.IsLateSubmission(new DateTime(2026, 11, 14, 16, 30, 0), chosen));
        Assert.True(CompetitionStatusResolver.IsLateSubmission(new DateTime(2026, 11, 14, 16, 30, 1), chosen));
    }

    /// <summary>Date filters include the whole "To" day: [From 00:00, To+1 00:00).</summary>
    [Fact]
    public void DateRangeBounds()
    {
        var day = new DateOnly(2026, 11, 4);
        Assert.Equal(new DateTime(2026, 11, 4, 0, 0, 0), DateTimeHelper.StartOfDay(day));
        Assert.Equal(new DateTime(2026, 11, 5, 0, 0, 0), DateTimeHelper.StartOfNextDay(day));
    }

    /// <summary>TC-M10-03: From after To is refused; same day, open ends and empty dates are fine.</summary>
    [Fact]
    public void EnsureValidRange()
    {
        var day = new DateOnly(2026, 11, 4);
        var ex = Assert.Throws<InstituteOfFineArts.Web.Exceptions.BusinessException>(() => DateTimeHelper.EnsureValidRange(day, day.AddDays(-1), "From"));
        Assert.Equal(DateTimeHelper.InvalidDateRangeMessage, ex.Message);
        Assert.Equal("From", ex.Field);

        DateTimeHelper.EnsureValidRange(day, day);
        DateTimeHelper.EnsureValidRange(day, null);
        DateTimeHelper.EnsureValidRange(null, day);
        DateTimeHelper.EnsureValidRange(null, null);
    }
}
