using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Routes that a description names to each of its readers.
/// </summary>
// Without it, a reader sees the routes alone that they may call.
// It opens no route.
public sealed class Described(params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
        new JoinedRoute(routes)
            .Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(new DescriptionRule(IsForEachReader: true))
            )
);
