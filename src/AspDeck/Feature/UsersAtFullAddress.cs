using Limits = (
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions Requests,
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions LoginChecks
);

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets users with a valid login pass even if their IP address has used up its limit.
/// </summary>
// Such an address has as many login checks that let nobody pass as it has requests. Then its users wait too.
public sealed class UsersAtFullAddress() : FeatureEnvelope<Limits>((limits, _) =>
    limits.LoginChecks.PermitLimit = limits.Requests.PermitLimit
);
