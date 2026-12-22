using Microsoft.AspNetCore.Authentication;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using InstituteOfFineArts.Web.Infrastructure.Caching;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Data.Seed;
using InstituteOfFineArts.Web.Infrastructure.Api;
using InstituteOfFineArts.Web.Infrastructure.Configuration;
using InstituteOfFineArts.Web.Infrastructure.Demo;
using InstituteOfFineArts.Web.Infrastructure.DependencyInjection;
using InstituteOfFineArts.Web.Infrastructure.FileStorage;
using InstituteOfFineArts.Web.Infrastructure.Live;
using InstituteOfFineArts.Web.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// Logging (NFR-16): ILogger<T> everywhere, written by Serilog to the console and to logs/ifa-<date>.log (one file a
// day, the last 7 kept). Passwords, cookies and connection strings are never logged.
builder.Host.UseSerilog((context, configuration) => configuration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(context.HostingEnvironment.ContentRootPath, "logs", "ifa-.log"),
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7));

// ===== Service registration (Dependency Injection) =====

// MVC: controllers + Razor views; validate the anti-forgery token on every POST form (CSRF protection)
// + audit log row for every POST in the Admin/Staff/Teacher/Student areas (F-M17-01, Infrastructure/Filters)
// UI texts go through IStringLocalizer<SharedResource> (Resources/SharedResource.resx), keyed by their English text.
// The site is English only, so every text is shown in English.
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        options.Filters.Add<InstituteOfFineArts.Web.Infrastructure.Filters.AuditActionFilter>();
        // Which live topics a page follows (Infrastructure/Live/LivePageFilter)
        options.Filters.Add<LivePageFilter>();
    })
    // Enums as text in JSON ("ONGOING", "BEST"…): read by the mobile app (case-insensitive both ways)
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(InstituteOfFineArts.Web.SharedResource)));
// The audit log service reads the current user and IP through IHttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Keep non-ASCII characters (e.g. Vietnamese text entered by users) as-is in the generated HTML
// instead of &#x...; entities. Dangerous characters < > & " ' are still encoded, so XSS protection is unchanged.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// Outside Development cookies are only ever sent over HTTPS (NFR-04): sign-in, anti-forgery and flash messages
var cookieSecurity = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = cookieSecurity);
builder.Services.Configure<CookieTempDataProviderOptions>(options => options.Cookie.SecurePolicy = cookieSecurity);

// Cookie authentication (M01) – design: docs/plan/02 section 7.1
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Not signed in → login page; wrong role → 403 page
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.AccessDeniedPath = "/error/403";

        // Expires after 30 minutes of inactivity; every request extends it
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        // Cookie readable by the server only (cannot be stolen by JavaScript)
        options.Cookie.Name = "IFA.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = cookieSecurity;

        // Every request: the account must still be active with the same security stamp. Locking it, changing its
        // role or its password ends this session at once (BR-05), "Remember me" included
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<InstituteOfFineArts.Web.Data.AppDbContext>();
            if (!await SessionValidator.IsCurrentAsync(
                    db, context.Principal, context.HttpContext.RequestAborted))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// Sign-in attempts per IP address: at most 20 a minute on the web and app login. Together with the
// per-user-name block in AuthService (5 wrong passwords → 15 minutes) this keeps password guessing slow.
// Web: an empty 429 shows the friendly error page; API: ProblemDetails JSON like the other errors.
builder.Services.AddRateLimiter(options =>
{
    // Uploads and the mobile API, per account (Infrastructure/Security/RequestRateLimit)
    options.GlobalLimiter = RequestRateLimit.Create();
    options.AddPolicy(LoginRateLimit.PolicyName, context =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = LoginRateLimit.PermitsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
        {
            await context.HttpContext.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = RequestRateLimit.MessageFor(context.HttpContext),
            }, cancellationToken);
        }
    };
});

// Every page needs a signed-in user unless it says [AllowAnonymous]: a controller that forgets
// [Authorize] is closed by default instead of open to everyone. Public pages (home, competitions, gallery, files,
// errors, login, password reset) and the static files are marked anonymous explicitly.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Upload size limit (BR-17, task BE1-03; widened 16/11/2026): an entry has up to 5 pictures of ≤ Upload:MaxFileSizeBytes
// (10 MB) each, plus 1 MB for the other form fields. Applied to every request body (Kestrel and IIS) and to multipart
// forms; a larger request shows the 413 error page.
var maxRequestBytes = builder.Configuration.GetValue<long>("Upload:MaxFileSizeBytes", 10 * 1024 * 1024)
                      * InstituteOfFineArts.Web.Infrastructure.FileStorage.UploadOptions.MaxImagesPerSubmission + 1024 * 1024;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxRequestBytes);
builder.Services.Configure<IISServerOptions>(options => options.MaxRequestBodySize = maxRequestBytes);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = maxRequestBytes);

// Development: connection string to the Docker SQL Server built from the repository's .env (the file docker-compose.yml
// reads), so a fresh clone runs with "docker compose up -d" + "dotnet run" and no User Secrets.
// User Secrets / environment variables still override it; without a .env, appsettings.json applies.
builder.AddDockerEnvConnectionString();

// Demo mode (launch profile "demo", Development only): its own database and uploads
builder.UseDemoMode();

// Public pages kept in memory for guests (Infrastructure/Caching)
builder.Services.AddPublicPageCache();

// Pages, JSON and scripts are sent compressed. Safe over HTTPS too: the anti-forgery token in a page is different every
// time, so its compressed size gives nothing away (BREACH)
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

// Live updates (SignalR): every successful save tells the open pages and app screens what changed (Infrastructure/Live)
builder.Services.AddSignalR();
builder.Services.AddSingleton<ILiveSignals, LiveSignals>();
builder.Services.AddSingleton<ScheduleAlarm>();
builder.Services.AddSingleton<LiveChangeInterceptor>();

// Database: EF Core + SQL Server; table/column names converted to snake_case (account, password_hash…)
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .AddInterceptors(services.GetRequiredService<LiveChangeInterceptor>())
           .UseSnakeCaseNamingConvention()
           // MARS is on, so EF cannot use savepoints inside a transaction; the code that opens a transaction
           // rolls the whole transaction back on failure, so the warning (one line per SaveChanges) is only noise
           .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.SqlServerEventId.SavepointsDisabledBecauseOfMARS)));

// Business services: every XxxService class in Services/Implementations is registered automatically
// → adding a new service does NOT require editing this file
builder.Services.AddApplicationServices();

// Upload settings (root folder, 10 MB limit, thumbnail width) used by FileStorageService – task BE1-04
builder.Services.Configure<UploadOptions>(builder.Configuration.GetSection(UploadOptions.SectionName));

// E-mail settings (SMTP or .eml pickup folder) used by EmailService – task BE1-OPT
builder.Services.Configure<InstituteOfFineArts.Web.Infrastructure.Email.EmailOptions>(builder.Configuration.GetSection("Email"));

// Links in e-mails (password reset) must point to the real site. Outside Development the address is never taken from
// the request (its Host header is chosen by whoever sends it, so a reset link could point to another site and leak
// the token): Email:AppBaseUrl is required and the application refuses to start without it.
if (!builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(builder.Configuration["Email:AppBaseUrl"]))
{
    throw new InvalidOperationException(
        "Email:AppBaseUrl is not configured. Set it to the public address of the site (e.g. https://ifa.example.com) "
        + "so that links in e-mails cannot be redirected through the Host header.");
}

// Push notifications to the mobile app (Firebase Cloud Messaging): off until Push:ServiceAccountPath points to the
// Firebase service account key, which is kept out of git (User Secrets / environment). One sender for the whole app.
builder.Services.Configure<InstituteOfFineArts.Web.Infrastructure.Push.PushOptions>(
    builder.Configuration.GetSection(InstituteOfFineArts.Web.Infrastructure.Push.PushOptions.SectionName));
builder.Services.AddSingleton<InstituteOfFineArts.Web.Infrastructure.Push.IPushSender,
    InstituteOfFineArts.Web.Infrastructure.Push.FcmPushSender>();

// QuestPDF (report PDF export, F-M14-01): free Community license, set once for the whole application
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// E-mails and push of the notifications are sent in the background, outside the requests
builder.Services.AddSingleton<InstituteOfFineArts.Web.Infrastructure.BackgroundJobs.INotificationDeliveryQueue,
    InstituteOfFineArts.Web.Infrastructure.BackgroundJobs.NotificationDeliveryQueue>();

// Background jobs: every BackgroundService in Infrastructure/BackgroundJobs is registered automatically
builder.Services.AddBackgroundJobs();

// JSON Web API for the Flutter mobile app (mobile/): JWT bearer login + CORS, controllers in Controllers/Api
builder.AddMobileApi();

var app = builder.Build();

// Create the upload root (outside wwwroot) at start-up so the first upload does not fail
var uploadOptions = builder.Configuration.GetSection(UploadOptions.SectionName).Get<UploadOptions>() ?? new UploadOptions();
Directory.CreateDirectory(uploadOptions.ResolveRoot(app.Environment.ContentRootPath));

// ===== Request pipeline =====

// Development: create the database + sample data (Data/Seed/DbSeeder.cs)
// Production: database up to date + first administrator when asked for (Data/FirstRun.cs); HSTS (browsers keep using HTTPS)
if (app.Environment.IsDevelopment())
{
    await DbSeeder.SeedAsync(app.Services);
}
else
{
    await FirstRun.PrepareAsync(app.Services, app.Configuration);
    app.UseHsts();
}

app.UseSecurityHeaders();

// Friendly error pages in every environment (F-M01-07): unhandled exception → /error/500 (logged; details shown
// on the page in Development only); empty 4xx/5xx responses such as 404 → /error/{code}. See ErrorController.
// Requests to /api get ProblemDetails JSON instead (Infrastructure/Api/ApiSetup.cs).
app.UseErrorHandling();

// Reject oversized requests up front with 413 (→ "File too large" page). Without this, the anti-forgery check
// reads the form first, hits the size limit and answers 400 "Bad request". Requests without a Content-Length
// (chunked) are still stopped by the Kestrel/IIS limit above.
// Skipped while the error page itself is being rendered (re-execute keeps the original Content-Length).
app.Use(async (context, next) =>
{
    if (context.Request.ContentLength > maxRequestBytes
        && context.Features.Get<IStatusCodeReExecuteFeature>() == null)
    {
        if (context.IsApiRequest())
        {
            await ApiSetup.WriteProblemAsync(context, StatusCodes.Status413PayloadTooLarge,
                $"The file is too large (maximum {maxRequestBytes / 1024 / 1024 - 1} MB).");
            return;
        }
        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        return;
    }
    await next();
});

// Formatting culture fixed to en-US so numbers, dates and USD amounts are parsed and formatted the same way on every
// machine, even when Windows uses another language (e.g. vi-VN uses "," for decimals).
// UI texts: English only. No culture provider is read (no cookie, Accept-Language or query string), so even a browser
// that still has the old language cookie gets English.
var english = new CultureInfo(InstituteOfFineArts.Web.Helpers.AppCultures.English);
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(english),
    SupportedCultures = new[] { english },
    SupportedUICultures = new[] { english },
    RequestCultureProviders = [],
});

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseRouting();
// CORS for the mobile app's API calls (policy used by Infrastructure/Api/ApiControllerBase only)
app.UseCors();

// Read the login cookie → User; must come before UseAuthorization
app.UseAuthentication();
// The app's live connection sends its token as access_token (WebSockets cannot carry an Authorization header)
app.UseLiveHubToken();
// Enforce [Authorize(Roles = ...)] on controllers
app.UseAuthorization();
// Limits sign-in attempts per IP address (endpoints marked [EnableRateLimiting(LoginRateLimit.PolicyName)]), uploads and
// API calls per account: after the sign-in check, so the account is known
app.UseRateLimiter();
// After the sign-in check: only guests get a kept page
app.UseOutputCache();

// Static files in wwwroot (css, js, lib, img): open to everyone (the login page needs its stylesheets)
app.MapStaticAssets().AllowAnonymous();

// Live updates: browsers and the app listen here (guests too; the CORS policy lets the app's web build connect)
app.MapHub<LiveHub>(LiveHub.Path).AllowAnonymous().RequireCors(ApiSetup.CorsPolicy);

// Route for the areas (Admin, Staff, Teacher, Student) – must come before the default route
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

// Default route for shared controllers (Home, Account, Files…)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Any other address: "page not found" for everyone. Without this a guest who mistypes an address is asked to sign in
app.MapFallback("{*path}", context => context.IsApiRequest()
        ? ApiSetup.WriteProblemAsync(context, StatusCodes.Status404NotFound, "Not found.")
        : Task.FromResult(context.Response.StatusCode = StatusCodes.Status404NotFound))
    .AllowAnonymous();

app.Run();
