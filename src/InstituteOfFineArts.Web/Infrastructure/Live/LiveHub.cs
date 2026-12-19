using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>
/// SignalR hub at <c>/hubs/live</c> (live updates). Browsers and the app only listen: the server sends
/// <c>changed(topics)</c> (see <see cref="LiveTopics"/>), and the page or screen that shows one of those topics loads
/// itself again. Guests may connect too (the public competition pages are live as well); a signed-in connection (web
/// cookie, or the app's token as <c>access_token</c>) also gets the signals of its own notifications.
/// SignalR uses WebSockets and falls back to Server-Sent Events or long polling where WebSockets are not available.
/// </summary>
[AllowAnonymous]
public class LiveHub : Hub
{
    /// <summary>Address of the hub.</summary>
    public const string Path = "/hubs/live";

    /// <summary>Name of the client method that receives the topics.</summary>
    public const string ChangedMethod = "changed";
}
