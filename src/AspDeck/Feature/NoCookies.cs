using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Feature;

/// <summary>
/// Feature that keeps cookies out of the calls from other websites.
/// </summary>
public sealed class NoCookies() : FeatureEnvelope<CorsPolicy>((policy, _) => policy.SupportsCredentials = false);
