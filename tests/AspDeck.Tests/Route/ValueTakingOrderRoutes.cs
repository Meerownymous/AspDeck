using AspDeck.Http;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that read an order and take a new one, each by its request values.
/// </summary>
public sealed class ValueTakingOrderRoutes() : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/{id}")
            .Taking(new RouteValue<int>("id"))
            .Responding(id => $"Order {id}", new Ok200()),
        new Post("/")
            .Taking(new JsonBody<NewOrder>())
            .Responding(order => order.Item, new Ok200())
    )
);
