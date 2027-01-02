namespace AspDeck.Route;

/// <summary>
/// Mark of a route that must be the only one with its path and method.
/// </summary>
public sealed record PathOwner(string Name);
