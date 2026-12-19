using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Live;
using InstituteOfFineArts.Web.Services.Interfaces;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// Timeline job (BR-29): runs <see cref="IScheduleService"/> at start-up, at the exact time of the next date of any
/// competition, whenever a competition is saved, and at least every 10 minutes (results that were late because a grade was
/// missing). At the time of a date it also updates the stored statuses and sends the live signal <c>clock</c>, so the open
/// pages and app screens show that a competition was announced, opened or closed.
/// Registered automatically by <c>AddBackgroundJobs</c> because it lives in this namespace.
/// </summary>
public class ScheduleBackgroundService : BackgroundService
{
    /// <summary>Longest time between two runs.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    /// <summary>Waited on top of the time left, so the date has surely been reached (a competition closes after its deadline).</summary>
    private static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(500);

    /// <summary>Creates a DI scope per run (the services and AppDbContext are scoped, the job is a singleton).</summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>Wakes the job when a competition was saved.</summary>
    private readonly ScheduleAlarm _alarm;

    /// <summary>Tells the open pages and app screens.</summary>
    private readonly ILiveSignals _signals;

    /// <summary>Logs failures.</summary>
    private readonly ILogger<ScheduleBackgroundService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ScheduleBackgroundService(IServiceScopeFactory scopeFactory, ScheduleAlarm alarm, ILiveSignals signals,
        ILogger<ScheduleBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _alarm = alarm;
        _signals = signals;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            DateTime? next = null;
            while (true)
            {
                next = await RunOnceAsync(reached: next <= DateTimeHelper.Now, stoppingToken);
                await _alarm.WaitAsync(Wait(next, DateTimeHelper.Now), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown of the application
            _logger.LogInformation("Schedule job stopped");
        }
    }

    /// <summary>How long to sleep: until just after the next date, at most <see cref="Interval"/>.</summary>
    /// <param name="next">Next date of a competition, or null</param>
    /// <param name="now">Current time</param>
    public static TimeSpan Wait(DateTime? next, DateTime now)
        => next is { } moment && moment - now + Margin < Interval
            ? (moment > now ? moment - now : TimeSpan.Zero) + Margin
            : Interval;

    /// <summary>One run in its own DI scope; errors are logged so the next run still happens.</summary>
    /// <param name="reached">True when a date of a competition was reached: the statuses changed by themselves</param>
    /// <param name="stoppingToken">Cancelled when the application shuts down</param>
    /// <returns>The next date of a competition, or null (none, or the run failed)</returns>
    public async Task<DateTime?> RunOnceAsync(bool reached, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var schedule = scope.ServiceProvider.GetRequiredService<IScheduleService>();
            // Taken before the work: a date reached during the run is then handled by the next one
            var now = DateTimeHelper.Now;
            if (reached)
            {
                await scope.ServiceProvider.GetRequiredService<IStatusSyncService>().SyncAsync(cancellationToken: stoppingToken);
            }
            await schedule.RunAsync(cancellationToken: stoppingToken);
            return await schedule.NextMomentAsync(now, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown during a run: let ExecuteAsync stop the loop
            throw;
        }
        catch (Exception ex)
        {
            // e.g. database not reachable: log and try again at the next tick
            _logger.LogError(ex, "Schedule job failed; it will run again in {Interval}", Interval);
            return null;
        }
        finally
        {
            // Also when the work failed: the pages calculate the status from the dates themselves
            if (reached) _signals.Send([LiveTopics.Clock], []);
        }
    }
}
