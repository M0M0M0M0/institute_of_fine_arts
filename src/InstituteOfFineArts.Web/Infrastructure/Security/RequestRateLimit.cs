using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;

namespace InstituteOfFineArts.Web.Infrastructure.Security;

/// <summary>
/// Requests a client may send per minute, so one script cannot fill the disk or keep the server busy: uploads (web and
/// app) and calls of the mobile API. Counted per account, or per IP address for guests (a whole class may share one,
/// so guests get more). Sign-in has its own, stricter limit (LoginRateLimit).
/// </summary>
public static class RequestRateLimit
{
    /// <summary>Forms with files per minute (one entry with 5 pictures is one form).</summary>
    public const int UploadsPerMinute = 30;

    /// <summary>API calls per minute of a signed-in user.</summary>
    public const int ApiPerMinute = 600;

    /// <summary>API calls per minute of an IP address without sign-in.</summary>
    public const int GuestApiPerMinute = 1200;

    /// <summary>Message when a limit is reached.</summary>
    public const string Message = "Too many requests. Please wait a minute and try again.";

    /// <summary>The limiter for all requests; pages and pictures of the website are not limited.</summary>
    public static PartitionedRateLimiter<HttpContext> Create() => PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        // The error page of a refused request runs through here again: never refuse that one
        if (context.Features.Get<IStatusCodeReExecuteFeature>() != null) return RateLimitPartition.GetNoLimiter("");

        var signedIn = context.User.Identity?.IsAuthenticated == true;
        var client = signedIn ? "user " + context.User.GetAccountId() : "ip " + context.Connection.RemoteIpAddress;
        if (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method))
        {
            if (context.Request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) == true)
            {
                return PerMinute("upload " + client, UploadsPerMinute);
            }
        }
        return context.Request.Path.StartsWithSegments("/api")
            ? PerMinute("api " + client, signedIn ? ApiPerMinute : GuestApiPerMinute)
            : RateLimitPartition.GetNoLimiter("");
    });

    /// <summary>The message for a refused request: sign-in or anything else.</summary>
    public static string MessageFor(HttpContext context)
        => context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>() != null ? LoginRateLimit.Message : Message;

    private static RateLimitPartition<string> PerMinute(string key, int permits)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
        });
}
