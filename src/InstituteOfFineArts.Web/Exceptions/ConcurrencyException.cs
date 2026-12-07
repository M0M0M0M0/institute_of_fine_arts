namespace InstituteOfFineArts.Web.Exceptions;

/// <summary>
/// A save was based on an outdated copy of the record: someone else changed or deleted it in the meantime (review B2,
/// rowversion columns). Thrown by AppDbContext instead of DbUpdateConcurrencyException; web pages show the message like
/// any business error, the API answers 409 Conflict.
/// </summary>
public class ConcurrencyException : BusinessException
{
    /// <summary>Message shown to the user.</summary>
    public const string DefaultMessage = "Someone else changed this record at the same moment. Reload the page and try again.";

    /// <summary>Creates the exception with the standard message.</summary>
    /// <param name="inner">The EF Core exception</param>
    public ConcurrencyException(Exception? inner = null) : base(DefaultMessage)
    {
        Inner = inner;
    }

    /// <summary>Creates the exception with a more precise message (e.g. "you saved it in another window").</summary>
    /// <param name="message">Message shown to the user</param>
    public ConcurrencyException(string message) : base(message)
    {
    }

    /// <summary>The original EF Core exception (for the log).</summary>
    public Exception? Inner { get; }
}
