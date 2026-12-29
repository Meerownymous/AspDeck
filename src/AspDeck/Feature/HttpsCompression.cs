using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Feature;

/// <summary>
/// Feature that compresses answers over HTTPS too.
/// </summary>
// A compressed answer that also repeats text of its request gives its secrets away by its length.
public sealed class HttpsCompression() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.EnableForHttps = true
);
