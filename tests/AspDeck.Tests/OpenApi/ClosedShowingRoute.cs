using AspDeck.OpenApi;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Description whose readers see closed routes in development.
/// </summary>
public sealed class ClosedShowingRoute(IRoute inner) : RouteEnvelope(
    inner.Configure,
    endpoints =>
        inner.Map(
            endpoints
                .MapGroup("")
                .WithMetadata(new ReaderRule(SeesClosedRoutes: true))
        )
);
