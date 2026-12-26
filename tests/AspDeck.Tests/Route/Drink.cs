using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Drink of one of several kinds.
/// </summary>
[JsonDerivedType(typeof(Coffee), "coffee")]
public abstract record Drink(string Name);
