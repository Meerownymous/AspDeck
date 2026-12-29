namespace AspDeck.Route;

/// <summary>
/// Mark of a route whose access is decided.
/// </summary>
// An IAccess in the metadata would not do, for a route may bring one that nobody asks.
public sealed record Opened(bool NeedsLogin, bool NeedsRole);
