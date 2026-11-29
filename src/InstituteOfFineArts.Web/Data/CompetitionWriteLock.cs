using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InstituteOfFineArts.Web.Data;

/// <summary>
/// Serialises the writes that decide a competition's results (review 26/11/2026, B1): publishing, and a judge saving or
/// deleting a grade. Each one runs in a transaction that first locks the competition's row; a second writer waits
/// until the first one commits and then reads the committed state (for instance GRADED, and is refused). So two
/// "Publish" clicks never both give awards, and a grade is never saved halfway through publishing.
/// <para>
/// The lock is a no-op update of the row (an exclusive row lock held until the end of the transaction). Lock first,
/// then read the competition: a read made before the lock may be stale. The in-memory database used by the unit tests
/// has no transactions: there the method returns null and the work runs as before.
/// </para>
/// </summary>
public static class CompetitionWriteLock
{
    /// <summary>
    /// Starts a transaction and locks the row of <paramref name="competitionId"/> until it ends. Returns null (no
    /// transaction) on a non-relational database. Commit with <see cref="CommitAsync"/>; disposing without commit rolls
    /// everything back.
    /// </summary>
    public static async Task<IDbContextTransaction?> BeginAsync(AppDbContext db, long competitionId, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsRelational())
        {
            return null;
        }
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [competition] SET [status] = [status] WHERE [id] = {competitionId}", cancellationToken);
        return transaction;
    }

    /// <summary>Commits the transaction of <see cref="BeginAsync"/> (nothing to do without one).</summary>
    public static Task CommitAsync(IDbContextTransaction? transaction, CancellationToken cancellationToken = default)
        => transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask;
}
