using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.RateLimiting;

namespace AspDeck.Limit;

/// <summary>
/// Rate limiter that gives each name a number of permits per time span.
/// </summary>
// The time span of a name begins with its first permit. AttemptAcquire uses permits up. AcquireAsync only holds them until
// the lease is disposed. AcquireAsync waits while others hold the last permits, and refuses if all of them are used up.
// AttemptAcquire may use up a permit that someone else holds. A refusal says how much of the time span is left. The first
// refusal in a time span also has a reason phrase. It forgets a name some time after its time span ends, and it forgets all
// names when it holds 100,000.
public sealed class FixedSpanRateLimiter(int limit, TimeSpan span, TimeProvider clock) : PartitionedRateLimiter<string>
{
    private const int MAX_NAMES = 100_000;

    private readonly ConcurrentDictionary<string, Usage> usages = new();
    private readonly StrongBox<long> lastSweep = new();
    private readonly StrongBox<long> heldNames = new();

    public override RateLimiterStatistics? GetStatistics(string resource) =>
        usages.TryGetValue(resource, out var usage)
            ? new RateLimiterStatistics
            {
                CurrentAvailablePermits =
                    IsOver(usage, clock.GetTimestamp())
                        ? limit
                        : Math.Max(0, limit - usage.Counts.Value.Used - usage.Counts.Value.Held),
                CurrentQueuedCount = usage.Turns.Count,
                TotalFailedLeases = usage.Counts.Value.Refusals
            }
            : default;

    protected override RateLimitLease AttemptAcquireCore(string resource, int permitCount)
    {
        var now = clock.GetTimestamp();
        var usage = permitCount == 0 ? KnownUsage(resource, now) : RunningUsage(resource, now);
        lock (usage.Turns)
        {
            var counts = usage.Counts.Value;
            var isUsedUp = IsUsedUp(counts, permitCount);
            if (permitCount > 0)
                usage.Counts.Value =
                    isUsedUp
                        ? counts with { Refusals = counts.Refusals + 1 }
                        : counts with { Used = counts.Used + permitCount };
            return isUsedUp ? Refusal(usage, counts, now) : new Lease(0, span, () => { });
        }
    }

    protected override ValueTask<RateLimitLease> AcquireAsyncCore(
        string resource,
        int permitCount,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetTimestamp();
        var known = KnownUsage(resource, now);
        var turn = new TaskCompletionSource<RateLimitLease>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(
            IsUsedUp(known.Counts.Value, permitCount) ? known : RunningUsage(resource, now),
            permitCount,
            turn
        );
        return
            turn.Task.IsCompleted
                ? new ValueTask<RateLimitLease>(turn.Task)
                : LeaseAtTurn(turn, cancellationToken);
    }

    private static async ValueTask<RateLimitLease> LeaseAtTurn(
        TaskCompletionSource<RateLimitLease> turn,
        CancellationToken cancel
    )
    {
        using var cancelling = cancel.Register(() => turn.TrySetCanceled(cancel));
        return await turn.Task;
    }

    private Usage KnownUsage(string name, long now) =>
        usages.TryGetValue(name, out var usage) && IsOver(usage, now) is false
            ? usage
            : FreshUsage(now);

    private static Usage FreshUsage(long now) => new(now, new StrongBox<Counts>(), new Queue<Turn>());

    private bool IsOver(Usage usage, long now) => clock.GetElapsedTime(usage.Start, now) >= span;

    private Usage RunningUsage(string name, long now)
    {
        var usage =
            usages.AddOrUpdate(
                name,
                _ =>
                {
                    Interlocked.Increment(ref heldNames.Value);
                    return FreshUsage(now);
                },
                (_, earlier) => IsOver(earlier, now) ? FreshUsage(now) : earlier
            );
        if (usage.Start == now)
            ForgetNames(now);
        return usage;
    }

    private bool IsUsedUp(Counts counts, int permits) => Math.Max(permits, 1) > limit - counts.Used;

    private bool IsFree(Counts counts, int permits) => Math.Max(permits, 1) <= limit - counts.Used - counts.Held;

    private void Enqueue(Usage usage, int permits, TaskCompletionSource<RateLimitLease> lease)
    {
        lock (usage.Turns)
        {
            usage.Turns.Enqueue(new Turn(permits, lease));
            EndTurns(usage);
        }
    }

    private void EndTurns(Usage usage)
    {
        while (
            usage.Turns.TryPeek(out var turn)
            && (IsUsedUp(usage.Counts.Value, turn.Permits) || IsFree(usage.Counts.Value, turn.Permits))
        )
        {
            var counts = usage.Counts.Value;
            var isUsedUp = IsUsedUp(counts, turn.Permits);
            if (
                turn.Lease.TrySetResult(
                    isUsedUp
                        ? Refusal(usage, counts, clock.GetTimestamp())
                        : new Lease(0, span, () => GiveBack(usage, turn.Permits))
                )
                && isUsedUp is false
            )
                usage.Counts.Value = counts with { Held = counts.Held + turn.Permits };
            usage.Turns.Dequeue();
        }
    }

    private void GiveBack(Usage usage, int permits)
    {
        lock (usage.Turns)
        {
            var counts = usage.Counts.Value;
            usage.Counts.Value = counts with { Held = counts.Held - permits };
            EndTurns(usage);
        }
    }

    private void ForgetNames(long now)
    {
        var sweepSnapshot = Interlocked.Read(ref lastSweep.Value);
        if (Interlocked.Read(ref heldNames.Value) > MAX_NAMES)
        {
            usages.Clear();
            Interlocked.Exchange(ref heldNames.Value, 0);
        }
        else if (
            clock.GetElapsedTime(sweepSnapshot, now) >= span
            && Interlocked.CompareExchange(ref lastSweep.Value, now, sweepSnapshot) == sweepSnapshot
        )
        {
            foreach (var usage in usages.Where(usage => IsOver(usage.Value, now)))
                usages.TryRemove(usage);
            Interlocked.Exchange(ref heldNames.Value, usages.Count);
        }
    }

    private Lease Refusal(Usage usage, Counts counts, long now) =>
        new(
            counts.Refusals + 1,
            now > usage.Start
                ? span - clock.GetElapsedTime(usage.Start, now)
                : span,
            () => { }
        );

    private sealed record Usage(long Start, StrongBox<Counts> Counts, Queue<Turn> Turns);

    private readonly record struct Counts(int Used, int Held, long Refusals);

    private readonly record struct Turn(int Permits, TaskCompletionSource<RateLimitLease> Lease);

    private sealed class Lease(long refusals, TimeSpan remaining, Action giveBack) : RateLimitLease
    {
        private readonly StrongBox<int> disposals = new();

        public override bool IsAcquired => refusals == 0;

        public override IEnumerable<string> MetadataNames =>
            refusals switch
            {
                0 => [],
                1 => [MetadataName.RetryAfter.Name, MetadataName.ReasonPhrase.Name],
                _ => [MetadataName.RetryAfter.Name]
            };

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = metadataName == MetadataName.RetryAfter.Name ? remaining : "The permits are used up.";
            return MetadataNames.Contains(metadataName);
        }

        protected override void Dispose(bool disposing)
        {
            if (Interlocked.Exchange(ref disposals.Value, 1) == 0)
                giveBack();
            base.Dispose(disposing);
        }
    }
}
