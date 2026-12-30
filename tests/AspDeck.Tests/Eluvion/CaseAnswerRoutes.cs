using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Http;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Routes that answer one to six outcomes of a use case, each with a case answer.
/// </summary>
public sealed class CaseAnswerRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/one/{position}",
            new OutcomeAtPosition<Order>(new Order(Guid.Empty, "Green tea", 2))
                .Taking(new RouteValue<int>("position"))
                .Responding(new Ok200())
        ),
        new Get("/two/{position}",
            new OutcomeAtPosition<OneOf<Order, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(new Ok200(), new NotFound404())
        ),
        new Get("/three/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea")
            ).Taking(new RouteValue<int>("position"))
                .Responding(new Created201(), new Unprocessable422(), new Conflict409())
        ),
        new Get("/four/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea"),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    new Ok200(),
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
                    new Created201(),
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
                    new Ok200(),
                    new Unprocessable422(),
                    new Conflict409(),
                    new NotFound404(),
                    new Created201(),
                    new Gone()
                )
        )
    )
);
