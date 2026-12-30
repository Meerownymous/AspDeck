using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Refill of a cup, with its size as a name or a number.
/// </summary>
public sealed record Refill(
    string Tea,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CupSize>))] CupSize Size
);
