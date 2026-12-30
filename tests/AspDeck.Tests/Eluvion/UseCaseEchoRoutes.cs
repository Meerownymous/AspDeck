using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Routes that use a use case to send back a value from their path.
/// </summary>
public sealed class UseCaseEchoRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/use-case/id/{id}",
            new WishNoting<Guid>([])
                .Taking(new RouteValue<Guid>("id"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Get("/use-case/count/{count}",
            new WishNoting<int>([])
                .Taking(new RouteValue<int>("count"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Get("/use-case/price/{price}",
            new WishNoting<decimal>([])
                .Taking(new RouteValue<decimal>("price"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Get("/use-case/day/{day}",
            new WishNoting<DateOnly>([])
                .Taking(new RouteValue<DateOnly>("day"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Get("/use-case/size/{size}",
            new WishNoting<CupSize>([])
                .Taking(new RouteEnum<CupSize>("size"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Get("/use-case/name/{name}",
            new WishNoting<string>([])
                .Taking(new RouteValue<string>("name"))
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        )
    )
);
