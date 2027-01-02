namespace AspDeck.Route;

/// <summary>
/// Routes whose requests count for no limit, neither of a RequestLimit nor of a Limited.
/// </summary>
public sealed class Unlimited(params IRoute[] routes) : RouteEnvelope(
    new MarkedRoute(new LimitRule(AllowsLimit: false), routes)
);

/// <summary>
/// Smarts that take the limit off a route.
/// </summary>
public static partial class UnlimitedSmarts
{
    /// <summary>
    /// Route whose requests count for no limit.
    /// </summary>
    public static IRoute Unlimited(this IRoute route) =>
        new Unlimited(route);
}
