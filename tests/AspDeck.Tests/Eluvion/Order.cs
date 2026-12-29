namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order of some pieces of an item.
/// </summary>
public sealed record Order(Guid Id, string Item, int Count);
