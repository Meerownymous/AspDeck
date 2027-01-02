using System.Threading;
using AspDeck.Route;
using Eluvion.Seed;

public sealed class SaucerRoutes() : RouteEnvelope(
    new Get("/saucers/{size}",
        (int size, CancellationToken cancel) =>
            new AsSeed<int>(size)
                .Craft(inches => inches * 2)
                .Yield(cancel)
    )
);
