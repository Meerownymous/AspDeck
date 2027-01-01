using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using Eluvion.Refusal;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Route at /orders/{position} that gives an order or one of the common refusals.
/// </summary>
public sealed class CommonRefusalRoute() : RouteEnvelope(
    new Get("/orders/{position}",
        new OutcomeAtPosition<OneOf<Order, NoSuch<Guid>, Unacceptable, Forbidden, Conflict>>(
            new Order(Guid.Empty, "Green tea", 2),
            new NoSuch<Guid>(Guid.Empty),
            new Unacceptable("An order holds one piece at least."),
            new Forbidden("This is the order of somebody else."),
            new Conflict("The order is on its way."),
            new Conflict()
        ).Taking(new RouteValue<int>("position"))
            .Responding(new Ok200())
    )
);
