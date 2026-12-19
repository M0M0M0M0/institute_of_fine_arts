using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Live;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// Sends the live signal <c>clock</c> at midnight (server time, Asia/Ho_Chi_Minh). The statuses calculated from the
/// dates (a competition opens at 00:00 of its start date and closes after 23:59:59 of its end date; exhibitions
/// likewise) all change at that moment without anything being saved, so the open pages and app screens are told then.
/// It sleeps until midnight; it does not poll. Registered automatically by <c>AddBackgroundJobs</c>.
/// </summary>
public class LiveClockBackgroundService : BackgroundService
{
    private readonly ILiveSignals _signals;
    private readonly ILogger<LiveClockBackgroundService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public LiveClockBackgroundService(ILiveSignals signals, ILogger<LiveClockBackgroundService> logger)
    {
        _signals = signals;
        _logger = logger;
    }

    /// <summary>Time left until the next midnight, plus one second so the new day has surely begun.</summary>
    public static TimeSpan UntilNextDay(DateTime now) =>
        DateTimeHelper.StartOfNextDay(DateOnly.FromDateTime(now)) - now + TimeSpan.FromSeconds(1);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(UntilNextDay(DateTimeHelper.Now), stoppingToken);
                _signals.Send([LiveTopics.Clock], []);
                _logger.LogInformation("Live: a new day began, open pages were told");
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown of the application
        }
    }
}
