namespace AspDeck.Route;

/// <summary>
/// Smarts that limit the requests to a route.
/// </summary>
public static class LimitedSmarts
{
    /// <summary>
    /// Route to which each caller may send a number of requests in a span of time.
    /// </summary>
    public static IRoute Limited(this IRoute route, int requests, TimeSpan span) =>
        new Limited(requests, span, route);
}
