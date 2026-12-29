namespace AspDeck.Route;

/// <summary>
/// Whether a description names a route to readers who may not call it.
/// </summary>
public sealed record DescriptionRule(bool IsForEachReader);
