namespace InstituteOfFineArts.Web.Infrastructure.Security;

/// <summary>
/// Security headers of every response (NFR-04): instructions for the browser that limit the damage of a mistake
/// elsewhere, on top of the server-side checks.
/// </summary>
public static class SecurityHeaders
{
    /// <summary>
    /// What a page may load: only files of this site. Scripts must be files – a script typed into a page (XSS) does not
    /// run. Styles may be inline (style attributes, TinyMCE, SweetAlert2); pictures may also come from the page itself
    /// (preview of a chosen file). No other site may show our pages in a frame (clickjacking).
    /// </summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; "
        + "font-src 'self' data:; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    /// <summary>Adds the headers just before a response starts, so error pages have them too.</summary>
    public static void UseSecurityHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";                            // never guess the type of a file
            headers.XFrameOptions = "DENY";                                     // older browsers without frame-ancestors
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";     // other sites do not see our page addresses
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            return Task.CompletedTask;
        });
        return next(context);
    });
}
