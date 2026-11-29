using InstituteOfFineArts.Web.Infrastructure.Email;
using InstituteOfFineArts.Web.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Sends e-mail with MailKit (task BE1-OPT, used by M12 notifications and M16 forgot password).
/// With an SMTP host configured (Email:Host) the message is sent over SMTP; otherwise it is written as an .eml file
/// into the pickup folder (open it with any mail client). Errors are logged and reported as false, never thrown,
/// so a mail problem never breaks the user's action.
/// One instance (one request, or one background delivery) keeps its SMTP connection open between messages, so a batch
/// of notification e-mails logs in once instead of once per recipient (review B4). A failed send drops the connection
/// and the next message connects again; the connection is closed when the instance is disposed.
/// </summary>
public class EmailService : IEmailService, IAsyncDisposable, IDisposable
{
    /// <summary>SMTP connect/send timeout in milliseconds.</summary>
    private const int SmtpTimeoutMilliseconds = 15000;

    /// <summary>Messages sent over one connection before it is renewed (mail servers limit a session).</summary>
    public const int MessagesPerConnection = 50;

    /// <summary>Open SMTP connection of this instance, or null.</summary>
    private SmtpClient? _client;

    /// <summary>Messages sent over <see cref="_client"/>.</summary>
    private int _sentOnClient;

    /// <summary>E-mail settings (section "Email").</summary>
    private readonly EmailOptions _options;

    /// <summary>Content root used to resolve a relative pickup folder.</summary>
    private readonly IHostEnvironment _environment;

    /// <summary>Logs sent and failed e-mails (recipient and subject only, never the body).</summary>
    private readonly ILogger<EmailService> _logger;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public EmailService(IOptions<EmailOptions> options, IHostEnvironment environment, ILogger<EmailService> logger)
    {
        _options = options.Value;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> SendAsync(string toEmail, string toName, string subject, string htmlBody,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var message = BuildMessage(toEmail, toName, subject, htmlBody);

            // No SMTP server configured → keep the message as a file (development / demo)
            if (string.IsNullOrWhiteSpace(_options.Host))
            {
                var path = await WriteToPickupAsync(message, cancellationToken);
                _logger.LogInformation("E-mail \"{Subject}\" to {To} written to {Path}", subject, toEmail, path);
                return true;
            }

            await SendSmtpAsync(message, cancellationToken);
            _logger.LogInformation("E-mail \"{Subject}\" sent to {To} via {Host}", subject, toEmail, _options.Host);
            return true;
        }
        catch (Exception ex)
        {
            // Never propagate: the caller's action (e.g. a password reset request) must still succeed
            _logger.LogError(ex, "Sending e-mail \"{Subject}\" to {To} failed", subject, toEmail);
            return false;
        }
    }

    /// <summary>Builds the MIME message with the configured sender and an HTML body.</summary>
    private MimeMessage BuildMessage(string toEmail, string toName, string subject, string htmlBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        message.To.Add(new MailboxAddress(toName ?? string.Empty, toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();
        return message;
    }

    /// <summary>Writes the message as a uniquely named .eml file in the pickup folder; returns its path.</summary>
    private async Task<string> WriteToPickupAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        var folder = _options.ResolvePickupDirectory(_environment.ContentRootPath);
        Directory.CreateDirectory(folder);

        // Time prefix keeps the files sorted by creation; the GUID makes the name unique
        var fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml";
        var path = Path.Combine(folder, fileName);
        await message.WriteToAsync(path, cancellationToken);
        return path;
    }

    /// <summary>
    /// Sends the message over this instance's SMTP connection, connecting (and authenticating when a user name is
    /// configured) first when there is none. Any error drops the connection, so the next message starts afresh.
    /// </summary>
    private async Task SendSmtpAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        try
        {
            if (_client is not { IsConnected: true } || _sentOnClient >= MessagesPerConnection)
            {
                await CloseAsync();
                _client = new SmtpClient { Timeout = SmtpTimeoutMilliseconds };
                var security = _options.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
                await _client.ConnectAsync(_options.Host!, _options.Port, security, cancellationToken);

                // Servers such as Gmail require a login (Gmail: an app password, set via User Secrets)
                if (!string.IsNullOrEmpty(_options.UserName))
                {
                    await _client.AuthenticateAsync(_options.UserName, _options.Password ?? string.Empty, cancellationToken);
                }
            }
            await _client.SendAsync(message, cancellationToken);
            _sentOnClient++;
        }
        catch
        {
            await CloseAsync();
            throw;
        }
    }

    /// <summary>Closes the SMTP connection, if any (errors while closing are ignored).</summary>
    private async Task CloseAsync()
    {
        var client = _client;
        _client = null;
        _sentOnClient = 0;
        if (client == null)
        {
            return;
        }
        try
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Closing the SMTP connection failed");
        }
        finally
        {
            client.Dispose();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // Synchronous disposal (rare): drop the connection without the QUIT exchange
        _client?.Dispose();
        _client = null;
        GC.SuppressFinalize(this);
    }
}
