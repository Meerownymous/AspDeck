using System.Text.Json;

namespace AspDeck.Feature;

/// <summary>
/// Feature that reads and writes null in JSON for a value that isn't nullable, such as a string.
/// </summary>
// A missing value is still refused.
public sealed class UncheckedNulls() : FeatureEnvelope<JsonSerializerOptions>(
    (options, _) => options.RespectNullableAnnotations = false
);
