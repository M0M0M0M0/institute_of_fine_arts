using System.Net;
using System.Security.Claims;
using InstituteOfFineArts.Web.Infrastructure.Security;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace InstituteOfFineArts.Tests.Infrastructure;

/// <summary>NFR-04: uploads and API calls per minute, counted per account; pages are not limited.</summary>
public class RequestRateLimitTests
{
    private static DefaultHttpContext Request(string path, long? account = null, bool upload = false)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = upload ? "POST" : "GET";
        if (upload) context.Request.ContentType = "multipart/form-data; boundary=x";
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        if (account != null) context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, account.ToString()!)], "test"));
        return context;
    }

    /// <summary>The 31st upload of a minute is refused; another account and ordinary pages are not affected.</summary>
    [Fact]
    public void Uploads_PerAccount()
    {
        using var limiter = RequestRateLimit.Create();
        bool Allowed(DefaultHttpContext context) => limiter.AttemptAcquire(context).IsAcquired;

        for (var i = 0; i < RequestRateLimit.UploadsPerMinute; i++) Assert.True(Allowed(Request("/student/submissions/new", 1, upload: true)));

        Assert.False(Allowed(Request("/student/submissions/new", 1, upload: true)));
        Assert.True(Allowed(Request("/student/submissions/new", 2, upload: true)));
        Assert.True(Allowed(Request("/student", 1)));
        // The error page of the refused request is still shown
        var errorPage = Request("/error/429", 1, upload: true);
        errorPage.Features.Set<IStatusCodeReExecuteFeature>(new StatusCodeReExecuteFeature());
        Assert.True(Allowed(errorPage));
    }

    /// <summary>API: 600 a minute for an account, 1,200 for the guests of one address.</summary>
    [Theory]
    [InlineData(1L, RequestRateLimit.ApiPerMinute)]
    [InlineData(null, RequestRateLimit.GuestApiPerMinute)]
    public void Api_Limit(long? account, int permits)
    {
        using var limiter = RequestRateLimit.Create();
        for (var i = 0; i < permits; i++) Assert.True(limiter.AttemptAcquire(Request("/api/home", account)).IsAcquired);
        Assert.False(limiter.AttemptAcquire(Request("/api/home", account)).IsAcquired);
    }
}
