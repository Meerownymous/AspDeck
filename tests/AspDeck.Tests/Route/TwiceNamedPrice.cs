using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Price that can't be written as JSON, because two of its values have the same name.
/// </summary>
public sealed record TwiceNamedPrice(
    [property: JsonPropertyName("price")] decimal Net,
    [property: JsonPropertyName("price")] decimal Gross
);
