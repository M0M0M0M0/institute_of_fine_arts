using System.Runtime.CompilerServices;
using InstituteOfFineArts.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>
/// Sends the live signals of every successful save (<see cref="LiveTopics"/>), whatever saved it: a page, the API, or
/// a background job such as the automatic publishing of results. Added to AppDbContext in Program.cs only, so unit
/// tests that create their own context are not affected.
/// </summary>
public class LiveChangeInterceptor : SaveChangesInterceptor
{
    /// <summary>The rows of a save between "saving" and "saved" (ids of added rows are only known after the save).</summary>
    private readonly ConditionalWeakTable<DbContext, List<object>> _pending = new();

    private readonly ILiveSignals _signals;

    /// <summary>Wakes the schedule job when the dates of a competition may have changed; null in unit tests.</summary>
    private readonly ScheduleAlarm? _alarm;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public LiveChangeInterceptor(ILiveSignals signals, ScheduleAlarm? alarm = null)
    {
        _signals = signals;
        _alarm = alarm;
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Remember(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Remember(eventData.Context);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Signal(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        Signal(eventData.Context);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override void SaveChangesFailed(DbContextErrorEventData eventData) => Forget(eventData.Context);

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(eventData.Context);
        return Task.CompletedTask;
    }

    private void Remember(DbContext? context)
    {
        if (context == null) return;
        var changed = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity)
            .ToList();
        _pending.AddOrUpdate(context, changed);
    }

    private void Signal(DbContext? context)
    {
        if (context == null || !_pending.TryGetValue(context, out var changed)) return;
        _pending.Remove(context);
        if (changed.Any(e => e is Competition or CompetitionMilestone)) _alarm?.Ring();
        var (topics, accounts) = LiveTopics.For(changed);
        if (topics.Count > 0 || accounts.Count > 0) _signals.Send(topics, accounts);
    }

    private void Forget(DbContext? context)
    {
        if (context != null) _pending.Remove(context);
    }
}
