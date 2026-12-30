using AspDeck;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;

namespace Shop;

/// <summary>
/// Routes for the orders of the logged-in user.
/// </summary>
public sealed class OrderRoutes(IOrders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", (User user) => orders.Of(user)),
        new Get("/{id}")
            .Taking(new LoggedInUserValue(), new RouteValue<Guid>("id"))
            .Responding(orders.Search, new Ok(), new NotFound()),
        new Post("/")
            .Taking(new LoggedInUserValue(), new JsonBody<NewOrder>())
            .Responding(
                orders.Add,
                order => TypedResults.Created($"/orders/{order.Id}", order),
                new NotFound(),
                new Unprocessable()
            )
    )
);
