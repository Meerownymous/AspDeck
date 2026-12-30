using Microsoft.AspNetCore.ResponseCompression;

namespace AspDeck.Feature;

/// <summary>
/// Feature that also compresses answers over HTTPS.
/// </summary>
// If a compressed answer also repeats text from its request, its length can give away its secrets.
public sealed class HttpsCompression() : FeatureEnvelope<ResponseCompressionOptions>(
    (options, _) => options.EnableForHttps = true
);
