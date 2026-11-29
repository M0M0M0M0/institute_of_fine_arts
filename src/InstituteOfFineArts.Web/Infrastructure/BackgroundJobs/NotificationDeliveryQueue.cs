using System.Threading.Channels;

namespace InstituteOfFineArts.Web.Infrastructure.BackgroundJobs;

/// <summary>
/// E-mails and push messages of one notification, waiting to be sent (review 26/11/2026, B4). The notification rows
/// (the bell) are already saved when this is queued; only the outside deliveries wait.
/// </summary>
/// <param name="AccountIds">Receiving accounts</param>
/// <param name="Title">Title (e-mail subject, push title)</param>
/// <param name="Message">Plain-text message</param>
/// <param name="Link">Relative link, or null</param>
/// <param name="SendEmail">Also e-mail the accounts (push always follows the bell)</param>
public sealed record NotificationDelivery(IReadOnlyList<long> AccountIds, string Title, string Message, string? Link, bool SendEmail);

/// <summary>Hands notification deliveries from a request to <see cref="NotificationDeliveryBackgroundService"/>.</summary>
public interface INotificationDeliveryQueue
{
    /// <summary>Queues a delivery; false when the queue no longer accepts work (application stopping).</summary>
    bool TryEnqueue(NotificationDelivery delivery);

    /// <summary>The queued deliveries in order, waiting for new ones until cancelled.</summary>
    IAsyncEnumerable<NotificationDelivery> ReadAllAsync(CancellationToken cancellationToken);
}

/// <summary>
/// In-memory queue (one per application, singleton). Unbounded: a delivery is small and queuing must never make a
/// request wait. Deliveries still queued when the application stops are not sent (the bell rows stay), which is
/// accepted for notifications.
/// </summary>
public sealed class NotificationDeliveryQueue : INotificationDeliveryQueue
{
    private readonly Channel<NotificationDelivery> _channel =
        Channel.CreateUnbounded<NotificationDelivery>(new UnboundedChannelOptions { SingleReader = true });

    /// <inheritdoc />
    public bool TryEnqueue(NotificationDelivery delivery) => _channel.Writer.TryWrite(delivery);

    /// <inheritdoc />
    public IAsyncEnumerable<NotificationDelivery> ReadAllAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAllAsync(cancellationToken);
}
