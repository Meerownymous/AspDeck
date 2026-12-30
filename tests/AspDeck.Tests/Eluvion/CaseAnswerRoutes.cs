using AspDeck.CaseAnswer;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.CaseAnswer;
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
                .Responding(new Ok())
        ),
        new Get("/two/{position}",
            new OutcomeAtPosition<OneOf<Order, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(new Ok(), new NotFound())
        ),
        new Get("/three/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea")
            ).Taking(new RouteValue<int>("position"))
                .Responding(new Created(), new Unprocessable(), new Conflict())
        ),
        new Get("/four/{position}",
            new OutcomeAtPosition<OneOf<Order, RefusedCount, SoldOut, NoSuchOrder>>(
                new Order(Guid.Empty, "Green tea", 2),
                new RefusedCount(0),
                new SoldOut("Green tea"),
                new NoSuchOrder(Guid.Empty)
            ).Taking(new RouteValue<int>("position"))
                .Responding(
                    new Ok(),
                    new Unprocessable(),
                    new Conflict(),
                    new NotFound()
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
                    new Created(),
                    new Unprocessable(),
                    new Conflict(),
                    new NotFound(),
                    new NoContent()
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
                    new Ok(),
                    new Unprocessable(),
                    new Conflict(),
                    new NotFound(),
                    new Created(),
                    new Gone()
                )
        )
    )
);
