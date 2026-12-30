using Limits = (
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions Requests,
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions LoginChecks
);

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets users with a valid login through, even if their IP address has used up its limit.
/// </summary>
// Such an address gets as many login checks that let nobody through as it gets requests. After that, its users have to wait
// too.
public sealed class AddressLimitBypass() : FeatureEnvelope<Limits>((limits, _) =>
    limits.LoginChecks.PermitLimit = limits.Requests.PermitLimit
);
