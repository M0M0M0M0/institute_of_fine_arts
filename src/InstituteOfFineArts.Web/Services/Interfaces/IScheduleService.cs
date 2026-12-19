namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Acts on the typed milestones of the timeline (BR-29): announces competitions, reminds the judges before grading ends,
/// tells when grading ended unfinished or when equal scores give more awards than planned, and publishes the results on their day. Called every few minutes by the background
/// job; running it any number of times is safe (nobody is told the same thing twice).
/// The submission period and the grading dates need no job: they are checked on every request.
/// </summary>
public interface IScheduleService
{
    /// <summary>Does what is due on <paramref name="now"/>.</summary>
    /// <param name="now">Current time (default: now in the institute time zone)</param>
    /// <param name="cancellationToken">Stops the work when the application shuts down</param>
    Task<ScheduleResult> RunAsync(DateTime? now = null, CancellationToken cancellationToken = default);

    /// <summary>The next moment after <paramref name="now"/> at which a date of a competition is reached, or null.</summary>
    Task<DateTime?> NextMomentAsync(DateTime now, CancellationToken cancellationToken = default);
}

/// <summary>What one run did.</summary>
/// <param name="Announced">Competitions the students were told about</param>
/// <param name="Reminders">Notifications sent about grading that ends or ended, and about equal scores</param>
/// <param name="Published">Competitions published</param>
/// <param name="NotReady">Competitions whose results are due but cannot be published yet</param>
public sealed record ScheduleResult(int Announced, int Reminders, int Published, int NotReady);
