namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Wish to change the content of an order.
/// </summary>
public sealed record OrderEdit(Guid Id, NewOrder Content);
