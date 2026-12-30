namespace AspDeck.Route;

/// <summary>
/// Whether an description shows a route to readers who may not call it.
/// </summary>
public sealed record DescriptionRule(bool IsForEachReader);
