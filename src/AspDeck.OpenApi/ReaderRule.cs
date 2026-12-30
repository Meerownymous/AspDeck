namespace AspDeck.OpenApi;

/// <summary>
/// Whether the readers of a description see every closed route.
/// </summary>
// It only applies in development.
public sealed record ReaderRule(bool SeesClosedRoutes);
