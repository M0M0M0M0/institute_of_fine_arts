using System.Threading.Channels;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>
/// Wakes the schedule job (ScheduleBackgroundService) when a competition or one of its dates was saved, so it sleeps
/// until the next date of any competition instead of asking the database again and again.
/// </summary>
public class ScheduleAlarm
{
    /// <summary>One waiting ring is enough: several saves before the job wakes up count as one.</summary>
    private readonly Channel<bool> _rings = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>The dates may have changed.</summary>
    public void Ring() => _rings.Writer.TryWrite(true);

    /// <summary>Waits until <see cref="Ring"/> or at most <paramref name="longest"/>.</summary>
    /// <param name="longest">Longest wait</param>
    /// <param name="cancellationToken">Cancelled when the application shuts down</param>
    public async Task WaitAsync(TimeSpan longest, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(longest);
        try
        {
            await _rings.Reader.ReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The time is up
        }
    }
}
