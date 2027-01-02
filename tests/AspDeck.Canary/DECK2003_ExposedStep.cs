using System;
using AspDeck.Eluvion;
using AspDeck.Route;
using Eluvion;
using Eluvion.UseCase;

public sealed class SaucerRoutes(IUseCase<ValueTuple, int> counting) : RouteEnvelope(
    new Get("/saucers",
        counting
            .RetryingWhen(count => count == 0, attempts: 2)
            .Taking()
    )
);
