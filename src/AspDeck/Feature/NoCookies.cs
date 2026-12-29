using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets no page of another website call with a cookie.
/// </summary>
public sealed class NoCookies() : FeatureEnvelope<CorsPolicy>((policy, _) => policy.SupportsCredentials = false);
