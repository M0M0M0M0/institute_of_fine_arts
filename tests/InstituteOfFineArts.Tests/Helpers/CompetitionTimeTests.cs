using InstituteOfFineArts.Web.Helpers;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>Optional times of the timeline (BR-29): the usual time of each date, and how they are written.</summary>
public class CompetitionTimeTests
{
    private static readonly DateOnly Day = new(2026, 12, 21);

    [Fact]
    public void WithoutATime_StartOrEndOfTheDay()
    {
        Assert.Equal(new DateTime(2026, 12, 21, 0, 0, 0), CompetitionTime.From(Day, null));
        Assert.Equal(new DateTime(2026, 12, 21, 23, 59, 59), CompetitionTime.Until(Day, null));
    }

    [Fact]
    public void WithATime_ToTheMinute()
    {
        Assert.Equal(new DateTime(2026, 12, 21, 16, 30, 0), CompetitionTime.From(Day, new TimeOnly(16, 30, 45)));
        Assert.Equal(new DateTime(2026, 12, 21, 16, 30, 0), CompetitionTime.Until(Day, new TimeOnly(16, 30)));
        // 23:59 includes its whole minute
        Assert.Equal(CompetitionTime.Until(Day, null), CompetitionTime.Until(Day, new TimeOnly(23, 59)));
    }

    /// <summary>The form shows only a time that was chosen, and saving it again gives the same moment.</summary>
    [Theory]
    [InlineData(null, false)]
    [InlineData(null, true)]
    [InlineData("16:30", false)]
    [InlineData("16:30", true)]
    [InlineData("00:00", true)]
    [InlineData("23:59", false)]
    public void Form_RoundTrip(string? text, bool ends)
    {
        TimeOnly? time = text == null ? null : TimeOnly.Parse(text);
        DateTime Moment(TimeOnly? t) => ends ? CompetitionTime.Until(Day, t) : CompetitionTime.From(Day, t);
        Assert.Equal(time, CompetitionTime.Chosen(Moment(time), ends));
        Assert.Equal(Moment(time), Moment(CompetitionTime.Chosen(Moment(time), ends)));
    }

    [Fact]
    public void Texts()
    {
        DateTime open = CompetitionTime.From(Day, null), close = CompetitionTime.Until(Day, null), chosen = CompetitionTime.From(Day, new TimeOnly(16, 30));
        Assert.Equal("21 Dec 2026", CompetitionTime.Start(open));
        Assert.Equal("21 Dec 2026, 16:30", CompetitionTime.Start(chosen));
        Assert.Equal("21 Dec 2026, 23:59", CompetitionTime.End(close));
        Assert.Equal("21 Dec 2026 – 21 Dec 2026", CompetitionTime.Period(open, close));
        Assert.Equal("21 Dec 2026 – 21 Dec 2026, 16:30", CompetitionTime.Period(open, chosen));
        Assert.Equal("closes today at 16:30", CompetitionTime.Left(chosen, open));
        Assert.Equal("1 day left", CompetitionTime.Left(chosen, open.AddDays(-1).AddHours(23)));
    }
}
