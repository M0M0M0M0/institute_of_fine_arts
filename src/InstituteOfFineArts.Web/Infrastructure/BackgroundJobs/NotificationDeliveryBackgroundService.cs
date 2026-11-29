using InstituteOfFineArts.Web.Services.Interfaces;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// Sends the e-mails and push messages of the notifications, one queued delivery after another, outside the requests
/// (review 26/11/2026, B4): creating a competition or publishing results no longer waits for SMTP or Firebase, so a
/// slow mail server cannot hang the page and tempt the user to click again.
/// Registered automatically by <c>AddBackgroundJobs</c> because it lives in this namespace.
/// </summary>
public class NotificationDeliveryBackgroundService : BackgroundService
{
    /// <summary>Deliveries to send.</summary>
    private readonly INotificationDeliveryQueue _queue;

    /// <summary>Creates a DI scope per delivery (the services and AppDbContext are scoped, the job is a singleton).</summary>
    private readonly IServiceScopeFactory _scopeFactory;

    /// <summary>Logs failures and shutdown.</summary>
    private readonly ILogger<NotificationDeliveryBackgroundService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public NotificationDeliveryBackgroundService(INotificationDeliveryQueue queue, IServiceScopeFactory scopeFactory,
        ILogger<NotificationDeliveryBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var delivery in _queue.ReadAllAsync(stoppingToken))
            {
                await DeliverAsync(delivery, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Notification delivery job stopped");
        }
    }

    /// <summary>One delivery in its own DI scope; an error is logged and the next delivery still goes out.</summary>
    public async Task DeliverAsync(NotificationDelivery delivery, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
            await notifications.DeliverAsync(delivery, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delivering notification \"{Title}\" to {Count} account(s) failed", delivery.Title, delivery.AccountIds.Count);
        }
    }
}
