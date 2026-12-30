using Microsoft.AspNetCore.HttpsPolicy;

namespace AspDeck.Feature;

/// <summary>
/// Feature that makes a browser stick to HTTPS on every subdomain too.
/// </summary>
// Such a browser can no longer reach a subdomain without HTTPS.
public sealed class Subdomains() : FeatureEnvelope<HstsOptions>(
    (options, _) => options.IncludeSubDomains = true
);
