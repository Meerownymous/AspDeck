using AspDeck.Feature;
using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that leaves JSON uncompressed.
/// </summary>
public sealed class JsonExcludingFeature() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.ExcludedMimeTypes = ["application/json"]
);
