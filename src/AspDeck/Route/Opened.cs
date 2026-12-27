namespace AspDeck.Route;

/// <summary>
/// Mark that an Open leaves on a route.
/// </summary>
// An IAccess in the metadata would not do, for a route may bring one that nobody asks.
public sealed record Opened(bool NeedsLogin);
