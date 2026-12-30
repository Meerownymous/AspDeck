using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Feature;

/// <summary>
/// Feature that stops pages of other websites from sending cookies with their calls.
/// </summary>
public sealed class NoCookies() : FeatureEnvelope<CorsPolicy>((policy, _) => policy.SupportsCredentials = false);
