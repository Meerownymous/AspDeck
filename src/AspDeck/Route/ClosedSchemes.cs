namespace AspDeck.Route;

/// <summary>
/// ASP.NET names of logins that only count inside a Closed.
/// </summary>
public sealed record ClosedSchemes(params string[] Names);
