using Eluvion.Craft;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order made from a wish, with a new id.
/// </summary>
public sealed class WishAsOrder() : CraftEnvelope<NewOrder, Order>(wish =>
    new Order(Guid.NewGuid(), wish.Item, wish.Count)
);
