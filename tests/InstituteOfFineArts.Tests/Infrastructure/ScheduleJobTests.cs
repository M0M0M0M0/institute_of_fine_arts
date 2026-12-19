using InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;
using InstituteOfFineArts.Web.Infrastructure.Live;

namespace InstituteOfFineArts.Tests.Infrastructure;

/// <summary>The schedule job sleeps until the next date of a competition, or until a competition is saved (BR-29).</summary>
public class ScheduleJobTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 16, 0, 0);

    [Fact]
    public void Wait_UntilTheNextDate_AtMostTheInterval()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(120_500), ScheduleBackgroundService.Wait(Now.AddMinutes(2), Now));
        Assert.Equal(ScheduleBackgroundService.Interval, ScheduleBackgroundService.Wait(Now.AddDays(1), Now));
        Assert.Equal(ScheduleBackgroundService.Interval, ScheduleBackgroundService.Wait(null, Now));
        // Reached while the job was running: at once
        Assert.Equal(TimeSpan.FromMilliseconds(500), ScheduleBackgroundService.Wait(Now.AddSeconds(-3), Now));
    }

    [Fact]
    public async Task Alarm_EndsTheWait_OnceForSeveralRings()
    {
        var alarm = new ScheduleAlarm();
        alarm.Ring();
        alarm.Ring();
        await alarm.WaitAsync(TimeSpan.FromMinutes(5), CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        // Nothing rang since: waits the whole time, without an error
        var second = alarm.WaitAsync(TimeSpan.FromMilliseconds(50), CancellationToken.None);
        Assert.False(second.IsCompleted);
        await second.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Alarm_Shutdown_Cancels()
    {
        using var stop = new CancellationTokenSource();
        var wait = new ScheduleAlarm().WaitAsync(TimeSpan.FromMinutes(5), stop.Token);
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => wait);
    }
}
