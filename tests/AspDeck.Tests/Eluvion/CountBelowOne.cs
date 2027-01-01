using Eluvion.Craft;
using OneOf;
using Tonga;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Refusal of a wish for less than one piece.
/// </summary>
public sealed class CountBelowOne() : CraftEnvelope<NewOrder, IOptional<OneOf<Order, RefusedCount>>>(
    new ConditionalCraft<NewOrder, OneOf<Order, RefusedCount>>(
        wish => wish.Count < 1,
        wish => new RefusedCount(wish.Count)
    )
);
