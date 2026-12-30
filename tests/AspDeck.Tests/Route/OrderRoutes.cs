using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that read an order and take a new one.
/// </summary>
public sealed class OrderRoutes() : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/{id}", (int id) => $"Order {id}"),
        new Post("/", (NewOrder order) => order.Item)
    )
);
