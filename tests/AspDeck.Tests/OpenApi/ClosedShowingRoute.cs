using AspDeck.OpenApi;
using AspDeck.Route;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Description that also shows closed routes to its readers.
/// </summary>
public sealed class ClosedShowingRoute(IRoute inner) : RouteEnvelope(
    new MarkedRoute(new ReaderRule(SeesClosedRoutes: true), inner)
);
