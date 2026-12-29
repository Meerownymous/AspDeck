namespace AspDeck.Route;

/// <summary>
/// Whether the answer of a route may be compressed.
/// </summary>
public sealed record CompressionRule(bool AllowsCompression);
