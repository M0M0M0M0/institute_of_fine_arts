namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>
/// Deadline reminders (optional feature M12, F-M12-01): reminds active students who have not submitted
/// to an ONGOING competition that ends tomorrow. Called once a day by the background job; safe to run any number of
/// times because a student is never reminded twice about the same competition.
/// </summary>
public interface IDeadlineReminderService
{
    /// <summary>Sends the reminders due on <paramref name="now"/> and returns how many notifications were created.</summary>
    /// <param name="now">Current time (default: now in the institute time zone)</param>
    /// <param name="cancellationToken">Stops the work when the application shuts down</param>
    Task<int> SendRemindersAsync(DateTime? now = null, CancellationToken cancellationToken = default);
}
