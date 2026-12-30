using AspDeck;
using AspDeck.Route;

namespace Shop;

/// <summary>
/// Routes whose answers a browser does not store.
/// </summary>
public sealed class UnstoredRoutes(params IRoute[] routes) : RouteEnvelope(
    new MiddlewareRoute(
        (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return next(context);
        },
        routes
    )
);
