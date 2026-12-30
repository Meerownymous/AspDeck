using System.Text.Json.Serialization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Number of cups as a struct, with a secret that JSON leaves out.
/// </summary>
public readonly record struct Tally(int Cups, [property: JsonIgnore] int Secret);
