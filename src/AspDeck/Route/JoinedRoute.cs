namespace AspDeck.Route;

/// <summary>
/// Several routes as one.
/// </summary>
public sealed class JoinedRoute(params IRoute[] routes) : RouteEnvelope(
    builder =>
    {
        foreach (var route in routes)
            route.Configure(builder);
    },
    endpoints =>
    {
        foreach (var route in routes)
            route.Map(endpoints);
    }
);
