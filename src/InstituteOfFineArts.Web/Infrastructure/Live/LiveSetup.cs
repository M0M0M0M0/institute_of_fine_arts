using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>Sign-in of the app's live connection.</summary>
public static class LiveSetup
{
    /// <summary>
    /// On <see cref="LiveHub.Path"/>, a request carrying the app's JWT is signed in with it, checked like every API
    /// call (BR-05): in the <c>access_token</c> query value (browsers' WebSockets cannot send headers) or in the
    /// Authorization header (the app's client sends it there on every transport).
    /// Browsers use their sign-in cookie instead; without either the connection stays a guest's.
    /// </summary>
    public static void UseLiveHubToken(this WebApplication app)
    {
        app.UseWhen(
            c => c.Request.Path.StartsWithSegments(LiveHub.Path)
                 && (c.Request.Query.ContainsKey("access_token")
                     || c.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)),
            hub => hub.Use(async (context, next) =>
            {
                var result = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
                if (result.Succeeded) context.User = result.Principal;
                await next();
            }));
    }

    /// <summary>Reads the token of a live connection from the query string (JwtBearerEvents.OnMessageReceived).</summary>
    public static Task ReadHubToken(MessageReceivedContext context)
    {
        if (context.HttpContext.Request.Path.StartsWithSegments(LiveHub.Path)
            && context.Request.Query.TryGetValue("access_token", out var token))
        {
            context.Token = token;
        }
        return Task.CompletedTask;
    }
}
