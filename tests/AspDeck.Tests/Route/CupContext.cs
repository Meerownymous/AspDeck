using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// JSON of cups, refills and trays, prepared by the compiler.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Cup))]
[JsonSerializable(typeof(Refill))]
[JsonSerializable(typeof(Tray))]
public sealed partial class CupContext : JsonSerializerContext;
