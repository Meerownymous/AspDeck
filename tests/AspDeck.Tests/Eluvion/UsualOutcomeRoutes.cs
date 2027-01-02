using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Routes that give each outcome of Replycate, and leave every answer to the app.
/// </summary>
public sealed class UsualOutcomeRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/good/{position}",
            new OutcomeAtPosition<OneOf<Order, Done, Created<Order>, Accepted<int>>>(
                new Order(Guid.Empty, "Green tea", 2),
                new Done(),
                new Created<Order>(new Order(Guid.Empty, "Green tea", 2)),
                new Accepted<int>(7)
            ).Taking(new RouteValue<int>("position"))
        ),
        new Get("/refused/{position}",
            new OutcomeAtPosition<OneOf<Done, NoSuch<int>, Expired, TooMany, Unavailable, Incomplete<int>>>(
                new NoSuch<int>(7),
                new Expired("The link is too old."),
                new TooMany("Try again in a minute."),
                new Unavailable("The printer is off."),
                new Incomplete<int>(7)
            ).Taking(new RouteValue<int>("position"))
        ),
        new Get("/two/{position}",
            new OutcomeAtPosition<OneOf<Order, Unacceptable>>(new Unacceptable("Too few."))
                .Taking(new RouteValue<int>("position"))
        ),
        new Get("/three/{position}",
            new OutcomeAtPosition<OneOf<Order, Forbidden, Conflict>>(
                new Forbidden("Not yours."),
                new Conflict("On its way.")
            ).Taking(new RouteValue<int>("position"))
        ),
        new Get("/record/{position}",
            new OutcomeAtPosition<Order>(new Order(Guid.Empty, "Green tea", 2))
                .Taking(new RouteValue<int>("position"))
        ),
        new Get("/text/{position}",
            new OutcomeAtPosition<string>("tea")
                .Taking(new RouteValue<int>("position"))
        ),
        new Get("/done/{position}",
            new OutcomeAtPosition<Done>(new Done())
                .Taking(new RouteValue<int>("position"))
        ),
        new Get("/created/{position}",
            new OutcomeAtPosition<Created<string>>(new Created<string>("tea"))
                .Taking(new RouteValue<int>("position"))
        ),
        new Get("/missing/{position}",
            new OutcomeAtPosition<NoSuch<int>>(new NoSuch<int>(7))
                .Taking(new RouteValue<int>("position"))
        )
    )
);
