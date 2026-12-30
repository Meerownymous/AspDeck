using System.Threading.RateLimiting;

namespace AspDeck.Limit;

/// <summary>
/// Requests that each caller has in a time span, and the login checks an address still gets after that.
/// </summary>
public sealed record CallerLimit(PartitionedRateLimiter<string> Requests, PartitionedRateLimiter<string> LoginChecks);
