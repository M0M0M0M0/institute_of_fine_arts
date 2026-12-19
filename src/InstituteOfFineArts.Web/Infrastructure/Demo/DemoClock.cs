using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Live;
using InstituteOfFineArts.Web.Services.Interfaces;

namespace InstituteOfFineArts.Web.Infrastructure.Demo;

/// <summary>
/// Clock of the demo mode (<see cref="DemoMode"/>): moves the institute's time forward a day at a time, so that
/// everything that depends on the dates (a competition is announced, opens, closes, its results are published) can be
/// shown in a few minutes. The business rules do not change: they all read the time from <see cref="DateTimeHelper"/>.
/// The shift is kept in memory, so restarting the site returns to the real time.
/// </summary>
public class DemoClock
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILiveSignals _signals;
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public DemoClock(IServiceScopeFactory scopeFactory, ILiveSignals signals, IConfiguration configuration, IHostEnvironment environment)
    {
        _scopeFactory = scopeFactory;
        _signals = signals;
        Enabled = DemoMode.IsOn(configuration, environment);
    }

    /// <summary>False outside the demo mode: the clock cannot be moved.</summary>
    public bool Enabled { get; }

    /// <summary>Days the clock is ahead of the real time.</summary>
    public int DaysAhead => (int)DateTimeHelper.DemoShift.TotalDays;

    /// <summary>
    /// Goes to the next day: moves the clock, runs the daily work at once instead of waiting for the background jobs
    /// (statuses, announcements, automatic publishing, reminders), then tells the open pages and app screens.
    /// </summary>
    public async Task NextDayAsync()
    {
        EnsureEnabled();
        await _oneAtATime.WaitAsync();
        try
        {
            DateTimeHelper.DemoShift += TimeSpan.FromDays(1);
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IStatusSyncService>().SyncAsync();
            await scope.ServiceProvider.GetRequiredService<IScheduleService>().RunAsync();
            await scope.ServiceProvider.GetRequiredService<IDeadlineReminderService>().SendRemindersAsync();
        }
        finally
        {
            _oneAtATime.Release();
            _signals.Send([LiveTopics.Clock], []);
        }
    }

    /// <summary>Back to the real time. What already happened on the later days (e.g. published results) stays.</summary>
    public void Reset()
    {
        EnsureEnabled();
        DateTimeHelper.DemoShift = TimeSpan.Zero;
        _signals.Send([LiveTopics.Clock], []);
    }

    private void EnsureEnabled()
    {
        if (!Enabled) throw new InvalidOperationException("The clock can only be moved in demo mode.");
    }
}
