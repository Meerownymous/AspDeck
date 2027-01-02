namespace AspDeck.Route;

/// <summary>
/// Mark of a route whose access has been decided.
/// </summary>
public sealed record Opened(bool NeedsLogin, bool NeedsRole);
