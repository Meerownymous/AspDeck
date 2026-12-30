using AspDeck.Feature;
using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that doesn't compress JSON.
/// </summary>
public sealed class JsonExcludingFeature() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.ExcludedMimeTypes = ["application/json"]
);
