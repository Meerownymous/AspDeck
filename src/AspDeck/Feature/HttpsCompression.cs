using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Feature;

/// <summary>
/// Feature that also compresses answers over HTTPS.
/// </summary>
// An answer that repeats text from its request can then give away its secrets by its length.
public sealed class HttpsCompression() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.EnableForHttps = true
);
