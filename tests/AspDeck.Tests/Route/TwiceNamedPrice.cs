using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Price that JSON cannot write, because two of its values have one name.
/// </summary>
public sealed record TwiceNamedPrice(
    [property: JsonPropertyName("price")] decimal Net,
    [property: JsonPropertyName("price")] decimal Gross
);
