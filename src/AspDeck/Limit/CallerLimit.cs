using System.Threading.RateLimiting;

namespace AspDeck.Limit;

/// <summary>
/// Requests each caller has in a span of time, and login checks an address still has beyond them.
/// </summary>
public sealed record CallerLimit(PartitionedRateLimiter<string> Requests, PartitionedRateLimiter<string> LoginChecks);
