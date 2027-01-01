namespace AspDeck.Route;

/// <summary>
/// Routes that every reader of an description can see.
/// </summary>
// It doesn't open any route.
public sealed class Described(params IRoute[] routes) : RouteEnvelope(
    new MarkedRoute(new DescriptionRule(IsForEachReader: true), routes)
);

/// <summary>
/// Smarts that show a route in an description.
/// </summary>
public static partial class DescribedSmarts
{
    /// <summary>
    /// Route that every reader of an description can see.
    /// </summary>
    public static IRoute Described(this IRoute route) =>
        new Described(route);
}
