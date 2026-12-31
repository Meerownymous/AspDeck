using System.Text.Json;
using System.Text.Json.Serialization;

namespace AspDeck.Feature;

/// <summary>
/// Feature that writes the names of enums in camelCase, such as extraLarge.
/// </summary>
// It reads a name in any case, and refuses a number.
public sealed class CamelCaseEnums() : FeatureEnvelope<JsonSerializerOptions>(
    (options, _) =>
        options.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
        )
);
