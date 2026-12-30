namespace AspDeck.Route;

/// <summary>
/// Smarts that limit the requests to a route.
/// </summary>
public static class LimitedSmarts
{
    /// <summary>
    /// Route that limits how many requests each caller may send in a time span.
    /// </summary>
    public static IRoute Limited(this IRoute route, int requests, TimeSpan span) =>
        new Limited(requests, span, route);
}
