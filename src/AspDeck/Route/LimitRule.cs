namespace AspDeck.Route;

/// <summary>
/// Whether the requests to a route count for a limit.
/// </summary>
public sealed record LimitRule(bool AllowsLimit);
