using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Drink that can be one of several kinds.
/// </summary>
[JsonDerivedType(typeof(Coffee), "coffee")]
public abstract record Drink(string Name);
