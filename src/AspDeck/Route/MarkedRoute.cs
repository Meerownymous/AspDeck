using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Routes with a mark in their metadata.
/// </summary>
public sealed class MarkedRoute(object mark, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
        new JoinedRoute(routes)
            .Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(mark)
            )
);
