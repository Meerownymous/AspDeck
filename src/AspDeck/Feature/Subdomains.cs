using Microsoft.AspNetCore.HttpsPolicy;

namespace AspDeck.Feature;

/// <summary>
/// Feature that keeps a browser with HTTPS on each subdomain too.
/// </summary>
// A subdomain without HTTPS can no longer be reached by such a browser.
public sealed class Subdomains() : FeatureEnvelope<HstsOptions>(
    (options, _) => options.IncludeSubDomains = true
);
