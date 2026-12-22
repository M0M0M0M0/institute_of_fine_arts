using InstituteOfFineArts.Web.Infrastructure.Caching;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.SignalR;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>Sends live signals to the connected browsers and apps.</summary>
public interface ILiveSignals
{
    /// <summary>
    /// Tells every connection that <paramref name="topics"/> changed, and each account in
    /// <paramref name="notifiedAccounts"/> that its notifications changed. Never throws and never waits for the
    /// clients: a failed signal only means a screen is not refreshed by itself.
    /// </summary>
    void Send(IReadOnlyCollection<string> topics, IReadOnlyCollection<long> notifiedAccounts);
}

/// <summary>Sends the signals through <see cref="LiveHub"/> and empties the cache of the public pages.</summary>
public class LiveSignals : ILiveSignals
{
    private readonly IHubContext<LiveHub> _hub;
    private readonly IOutputCacheStore _cache;
    private readonly ILogger<LiveSignals> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public LiveSignals(IHubContext<LiveHub> hub, IOutputCacheStore cache, ILogger<LiveSignals> logger)
    {
        _hub = hub;
        _cache = cache;
        _logger = logger;
    }

    /// <inheritdoc />
    public void Send(IReadOnlyCollection<string> topics, IReadOnlyCollection<long> notifiedAccounts)
    {
        if (topics.Count > 0)
        {
            // First: the pages that load again now must not get the old copy
            Forget(_cache.EvictByTagAsync(PublicPageCache.Tag, CancellationToken.None).AsTask());
            Forget(_hub.Clients.All.SendAsync(LiveHub.ChangedMethod, topics.ToArray()));
        }
        if (notifiedAccounts.Count > 0)
        {
            // SignalR knows a connection's user by its NameIdentifier claim, which holds account.id
            var users = notifiedAccounts.Select(id => id.ToString()).ToList();
            Forget(_hub.Clients.Users(users).SendAsync(LiveHub.ChangedMethod, new[] { LiveTopics.Notifications }));
        }
    }

    /// <summary>Lets the send finish on its own; a failure is only logged.</summary>
    private void Forget(Task send) => send.ContinueWith(
        t => _logger.LogWarning(t.Exception, "Live signal could not be sent"),
        TaskContinuationOptions.OnlyOnFaulted);
}
