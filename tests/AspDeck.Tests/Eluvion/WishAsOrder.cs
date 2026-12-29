using Eluvion.Craft;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Wish as an order with an id of its own.
/// </summary>
public sealed class WishAsOrder() : CraftEnvelope<NewOrder, Order>(wish =>
    new Order(Guid.NewGuid(), wish.Item, wish.Count)
);
