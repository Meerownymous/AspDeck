using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.RateLimiting;

namespace AspDeck.Limit;

/// <summary>
/// Rate limiter that gives each name a number of permits in a span of time.
/// </summary>
// The span of a name begins with its first permit. A name that was refused gets no permit until the next span.
// A refusal says how long the span still takes. The first one of a span has a reason phrase too.
// It forgets a name some time after its span, and all names once it holds 100,000.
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
                CurrentAvailablePermits = IsOver(usage, clock.GetTimestamp()) ? limit : limit - usage.Permits,
                TotalFailedLeases = usage.Refusals
            }
            : default;

    protected override RateLimitLease AttemptAcquireCore(string resource, int permitCount)
    {
        var now = clock.GetTimestamp();
        return
            LeaseOf(
                permitCount == 0
                    ? UsageWith(
                        RunningUsage(resource, now),
                        permitCount
                    )
                    : CountUsage(resource, permitCount, now),
                now
            );
    }

    protected override ValueTask<RateLimitLease> AcquireAsyncCore(
        string resource,
        int permitCount,
        CancellationToken cancellationToken
    ) =>
        ValueTask.FromResult(
            AttemptAcquireCore(resource, permitCount)
        );

    private Usage RunningUsage(string name, long now) =>
        usages.TryGetValue(name, out var usage) && IsOver(usage, now) is false
            ? usage
            : new Usage(now, 0, 0);

    private bool IsOver(Usage usage, long now) => clock.GetElapsedTime(usage.Start, now) >= span;

    private bool Suffices(Usage usage, int permits) =>
        usage.Refusals == 0 && Math.Max(permits, 1) <= limit - usage.Permits;

    private Usage CountUsage(string name, int permits, long now)
    {
        var usage =
            usages.AddOrUpdate(
                name,
                _ =>
                {
                    Interlocked.Increment(ref heldNames.Value);
                    return UsageWith(new Usage(now, 0, 0), permits);
                },
                (_, earlier) =>
                    UsageWith(
                        IsOver(earlier, now) ? new Usage(now, 0, 0) : earlier,
                        permits
                    )
            );
        if (usage == new Usage(now, permits, 0))
            ForgetNames(now);
        return usage;
    }

    private Usage UsageWith(Usage usage, int permits) =>
        Suffices(usage, permits)
            ? usage with { Permits = usage.Permits + permits }
            : usage with { Refusals = usage.Refusals + 1 };

    private void ForgetNames(long now)
    {
        var earlierSweep = Interlocked.Read(ref lastSweep.Value);
        if (Interlocked.Read(ref heldNames.Value) > MAX_NAMES)
        {
            usages.Clear();
            Interlocked.Exchange(ref heldNames.Value, 0);
        }
        else if (
            clock.GetElapsedTime(earlierSweep, now) >= span
            && Interlocked.CompareExchange(ref lastSweep.Value, now, earlierSweep) == earlierSweep
        )
        {
            foreach (var usage in usages.Where(usage => IsOver(usage.Value, now)))
                usages.TryRemove(usage);
            Interlocked.Exchange(ref heldNames.Value, usages.Count);
        }
    }

    private Lease LeaseOf(Usage usage, long now) =>
        new(
            usage.Refusals,
            now > usage.Start
                ? span - clock.GetElapsedTime(usage.Start, now)
                : span
        );

    private readonly record struct Usage(long Start, int Permits, long Refusals);

    private sealed class Lease(long refusals, TimeSpan remaining) : RateLimitLease
    {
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
    }
}
