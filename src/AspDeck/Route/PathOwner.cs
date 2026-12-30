namespace AspDeck.Route;

/// <summary>
/// Mark of a route that must be the only one with its path and method.
/// </summary>
// The app doesn't start if a second route has them too. The exception names the owner.
public sealed record PathOwner(string Name);
