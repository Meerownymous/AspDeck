using Limits = (
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions Requests,
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions LoginChecks
);

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets users with a valid login through, even if their IP address has used up its limit.
/// </summary>
public sealed class AddressLimitBypass() : FeatureEnvelope<Limits>((limits, _) =>
    limits.LoginChecks.PermitLimit = limits.Requests.PermitLimit
);
