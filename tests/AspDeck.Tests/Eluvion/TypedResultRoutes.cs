using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Routes that answer one to six outcomes of a use case, each with a typed result.
/// </summary>
public sealed class TypedResultRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/one/{position}",
            new OutcomeAtPosition<Order>(new Order(Guid.Empty, "Green tea", 2))
                .Taking(new RouteValue<int>("position"))
                .Responding(TypedResults.Ok)
        ),
        new Get("/two/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0)
            ).Taking(new RouteValue<int>("position"))
                .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
        ),
        new Get("/three/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea")
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    order => TypedResults.Created($"/orders/{order.Id}", order),
                    TypedResults.UnprocessableEntity,
                    _ => TypedResults.Conflict()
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
                    TypedResults.Ok,
                    refused => TypedResults.BadRequest(refused.Count),
                    TypedResults.Conflict,
                    TypedResults.NotFound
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
                    TypedResults.Ok,
                    TypedResults.UnprocessableEntity,
                    TypedResults.Conflict,
                    TypedResults.NotFound,
                    _ => TypedResults.NoContent()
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
                    TypedResults.Ok,
                    TypedResults.UnprocessableEntity,
                    TypedResults.Conflict,
                    TypedResults.NotFound,
                    number => TypedResults.Accepted("/orders", number),
                    TypedResults.BadRequest
                )
        )
    )
);
