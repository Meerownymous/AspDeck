namespace AspDeck.OpenApi;

/// <summary>
/// Whether the readers of a description see every closed route in development.
/// </summary>
public sealed record ReaderRule(bool SeesClosedRoutes);
