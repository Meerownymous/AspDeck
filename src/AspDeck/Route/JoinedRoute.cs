namespace AspDeck.Route;

/// <summary>
/// Several routes as one.
/// </summary>
public sealed class JoinedRoute(params IRoute[] routes) : RouteEnvelope(
    endpoints =>
    {
        foreach (var route in routes)
            route.Map(endpoints);
    }
);
