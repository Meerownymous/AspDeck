using AspDeck.Feature;
using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that leaves each answer over HTTPS uncompressed.
/// </summary>
public sealed class PlainOverHttpsFeature() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.EnableForHttps = false
);
