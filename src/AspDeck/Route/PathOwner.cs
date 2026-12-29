namespace AspDeck.Route;

/// <summary>
/// Mark of a route that alone answers its path and method.
/// </summary>
// An app does not start with a second one. The exception names the owner.
public sealed record PathOwner(string Name);
