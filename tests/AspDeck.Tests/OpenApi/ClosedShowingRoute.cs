using AspDeck.OpenApi;
using AspDeck.Route;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Description that shows its readers closed routes too.
/// </summary>
public sealed class ClosedShowingRoute(IRoute inner) : RouteEnvelope(
    new MarkedRoute(new ReaderRule(SeesClosedRoutes: true), inner)
);
