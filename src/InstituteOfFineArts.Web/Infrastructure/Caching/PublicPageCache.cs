using Microsoft.AspNetCore.OutputCaching;

namespace InstituteOfFineArts.Web.Infrastructure.Caching;

/// <summary>
/// Public pages (home, gallery, exhibitions, and the same data in the API) are kept in memory for guests, so many
/// visitors at once cost one set of queries. Signed-in users always get a fresh page. LiveSignals empties the cache at
/// every saved change and whenever a date of a competition is reached; the short lifetime covers the rest (e.g. a
/// student's new name).
/// </summary>
public static class PublicPageCache
{
    /// <summary>Name of the policy for [OutputCache].</summary>
    public const string PolicyName = "public";

    /// <summary>All kept pages carry this tag.</summary>
    public const string Tag = "public";

    /// <summary>Longest time a page is kept.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);

    /// <summary>Cookie of a message for the next page ("You have been signed out"): that page is not taken from memory.</summary>
    private const string MessageCookie = ".AspNetCore.Mvc.CookieTempDataProvider";

    /// <summary>
    /// True when a message waits for this visitor. Public pages show the messages only then: reading them clears the
    /// cookie, and an answer that sets a cookie is never kept.
    /// </summary>
    public static bool HasMessage(HttpContext context) => context.Request.Cookies.ContainsKey(MessageCookie);

    /// <summary>
    /// Registers the cache. On top of ours, the framework's own rules apply: only GET, only 200, only guests, no answer
    /// that sets a cookie, one copy per address with its query string.
    /// </summary>
    public static void AddPublicPageCache(this IServiceCollection services)
        => services.AddOutputCache(options => options.AddPolicy(PolicyName, policy => policy
            .With(context => !HasMessage(context.HttpContext))
            .Expire(Lifetime).Tag(Tag)));
}
