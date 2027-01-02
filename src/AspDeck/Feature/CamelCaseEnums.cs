using System.Text.Json;
using System.Text.Json.Serialization;

namespace AspDeck.Feature;

/// <summary>
/// Feature that writes the names of enums in camelCase, such as extraLarge.
/// </summary>
// In JSON, it reads a name in any case and refuses a number. A path, a query and a header keep the C# names.
public sealed class CamelCaseEnums() : FeatureEnvelope<JsonSerializerOptions>(
    (options, _) =>
        options.Converters.Add(
            new SingleNameEnums(
                options,
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
            )
        )
);
