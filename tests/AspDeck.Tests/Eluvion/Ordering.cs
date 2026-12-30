using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Saves a new order, or refuses it because of its count.
/// </summary>
public sealed class Ordering(IOrders orders) : UseCaseEnvelope<NewOrder, OneOf<Order, RefusedCount>>(wish =>
    wish
        .VerifiedAgainst(new CountBelowOne())
        .Craft(new WishAsOrder())
        .Effect(new InOrders(orders))
        .Craft(new OrderAsOutcome())
);
