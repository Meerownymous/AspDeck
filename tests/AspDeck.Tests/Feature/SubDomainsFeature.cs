using AspDeck.Feature;
using Microsoft.AspNetCore.HttpsPolicy;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that keeps a browser on HTTPS for the subdomains too.
/// </summary>
public sealed class SubDomainsFeature() : FeatureEnvelope<HstsOptions>(
    (options, _) => options.IncludeSubDomains = true
);
