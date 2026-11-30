using InstituteOfFineArts.Web.Services.Interfaces;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// Timeline job (BR-29): runs <see cref="IScheduleService"/> at start-up and then every 10 minutes, so results due today
/// are published within 10 minutes after midnight, and as soon as the last grade is in when they are late.
/// Registered automatically by <c>AddBackgroundJobs</c> because it lives in this namespace.
/// </summary>
public class ScheduleBackgroundService : BackgroundService
{
    /// <summary>Time between two runs.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    /// <summary>Creates a DI scope per run (the services and AppDbContext are scoped, the job is a singleton).</summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>Logs failures.</summary>
    private readonly ILogger<ScheduleBackgroundService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ScheduleBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ScheduleBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown of the application
            _logger.LogInformation("Schedule job stopped");
        }
    }

    /// <summary>One run in its own DI scope; errors are logged so the next run still happens.</summary>
    /// <param name="stoppingToken">Cancelled when the application shuts down</param>
    public async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IScheduleService>().RunAsync(cancellationToken: stoppingToken);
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
        }
    }
}
