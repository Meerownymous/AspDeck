using AspDeck.Feature;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that lets another website read the header Location.
/// </summary>
public sealed class LocationExposingFeature() : FeatureEnvelope<CorsPolicy>(
    (policy, _) => policy.ExposedHeaders.Add("Location")
);
