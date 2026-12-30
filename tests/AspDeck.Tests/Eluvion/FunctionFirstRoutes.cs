using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Http;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Routes that answer two to six outcomes of a use case, with a function for the first one.
/// </summary>
public sealed class FunctionFirstRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/two/{position}",
            new OutcomeAtPosition<OneOf<Order, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    new NotFound404()
                )
        ),
        new Get("/three/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea")
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    new Unprocessable422(),
                    new Conflict409()
                )
        ),
        new Get("/four/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea"),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    new Unprocessable422(),
                    new Conflict409(),
                    new NotFound404()
                )
        ),
        new Get("/five/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut, NoSuchOrder, int>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea"),
                new NoSuchOrder(Guid.Empty),
                7
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    new Unprocessable422(),
                    new Conflict409(),
                    new NotFound404(),
                    new NoContent204()
                )
        ),
        new Get("/six/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut, NoSuchOrder, int, bool>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea"),
                new NoSuchOrder(Guid.Empty),
                7,
                true
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    new Unprocessable422(),
                    new Conflict409(),
                    new NotFound404(),
                    new Created201(),
                    new Gone()
                )
        )
    )
);
