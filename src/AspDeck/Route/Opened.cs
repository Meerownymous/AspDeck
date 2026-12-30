namespace AspDeck.Route;

/// <summary>
/// Mark of a route whose access has been decided.
/// </summary>
// An IAccess in the metadata wouldn't be enough, because a route may bring one that nobody asks.
public sealed record Opened(bool NeedsLogin, bool NeedsRole);
