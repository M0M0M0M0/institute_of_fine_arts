using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InstituteOfFineArts.Web.Data;

/// <summary>
/// Serialises the writes that decide where a painting is exhibited (BR-43, decided 29/11/2026): proposing it, adding it
/// directly, accepting it, recording or voiding its sale. A painting may be proposed to several exhibitions at once, but
/// it may only be accepted at exhibitions that are not held at the same time, which no index can express. Each of these
/// writes runs in a transaction that first locks the painting's submission row, so two staff members accepting the same
/// painting for two overlapping exhibitions at the same moment are handled one after the other, and the second one sees
/// the first acceptance.
/// <para>
/// Same technique as <see cref="CompetitionWriteLock"/>: a no-op update holds an exclusive row lock until the end of the
/// transaction; lock first, then read. Returns null on the in-memory database of the unit tests (no transactions), and
/// when a transaction is already open (the row is then locked inside it).
/// </para>
/// </summary>
public static class SubmissionWriteLock
{
    /// <summary>
    /// Starts a transaction and locks the row of <paramref name="submissionId"/> until it ends. Commit with
    /// <see cref="CompetitionWriteLock.CommitAsync"/>; disposing without commit rolls everything back.
    /// </summary>
    public static async Task<IDbContextTransaction?> BeginAsync(AppDbContext db, long submissionId, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsRelational())
        {
            return null;
        }
        var transaction = db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [submission] SET [updated_at] = [updated_at] WHERE [id] = {submissionId}", cancellationToken);
        return transaction;
    }
}
