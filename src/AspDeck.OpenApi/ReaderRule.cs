namespace AspDeck.OpenApi;

/// <summary>
/// Whether the readers of a description see each closed route.
/// </summary>
// It counts in development alone.
public sealed record ReaderRule(bool SeesClosedRoutes);
