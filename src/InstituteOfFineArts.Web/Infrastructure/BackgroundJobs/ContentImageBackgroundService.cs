using InstituteOfFineArts.Web.Services.Interfaces;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// Once a day (first a few minutes after start-up) deletes the description pictures nothing shows any more (BR-50).
/// Registered automatically by <c>AddBackgroundJobs</c> because it lives in this namespace.
/// </summary>
public class ContentImageBackgroundService : BackgroundService
{
    /// <summary>Wait before the first run and time between two runs.</summary>
    private static readonly TimeSpan Delay = TimeSpan.FromMinutes(5), Interval = TimeSpan.FromDays(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ContentImageBackgroundService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public ContentImageBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ContentImageBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(Delay, stoppingToken);
            while (true)
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown of the application
        }
    }

    /// <summary>One run in its own DI scope; errors are logged so the next run still happens.</summary>
    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var deleted = await scope.ServiceProvider.GetRequiredService<IContentImageService>().CleanUpAsync(stoppingToken);
            if (deleted > 0)
            {
                _logger.LogInformation("Deleted {Count} description picture(s) no text shows", deleted);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Description pictures could not be cleaned up; tried again in {Interval}", Interval);
        }
    }
}
