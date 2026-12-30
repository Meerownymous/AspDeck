using Eluvion.UseCase;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Finds an order by its id.
/// </summary>
public sealed class OrderSearch(IOrders orders) : UseCaseEnvelope<Guid, OneOf<Order, NoSuchOrder>>(id =>
    id.Craft(new FoundOrder(orders))
);
