using AspDeck.Ingredient;
using AspDeck.Limit;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Routes that share one limit on the requests each caller may send in a time span.
/// </summary>
// A caller is the user that the login of the route knows, otherwise the IP address. A request over the limit gets 429. A
// request counts for each limit around its route and for the RequestLimit of the app, even if one of them refuses it. The
// login's own routes are outside of it, so requests to them don't count here.
public sealed class Limited(int requests, TimeSpan span, TimeProvider clock, params IRoute[] routes) : RouteEnvelope(
    builder =>
    {
        new VerifiedLimit(nameof(Limited), requests, span)
            .Configure(builder);
        new JoinedRoute(routes)
            .Configure(builder);
    },
    endpoints =>
        new MarkedRoute(
            new CallerLimit(
                new FixedSpanRateLimiter(requests, span, clock),
                new FixedSpanRateLimiter(NO_LOGIN_CHECKS, span, clock)
            ),
            routes
        ).Map(endpoints)
)
{
    private const int NO_LOGIN_CHECKS = 0;

    /// <summary>
    /// Limited routes that use the system clock.
    /// </summary>
    public Limited(int requests, TimeSpan span, params IRoute[] routes) : this(
        requests,
        span,
        TimeProvider.System,
        routes
    )
    { }
}

/// <summary>
/// Smarts that limit the requests to a route.
/// </summary>
public static partial class LimitedSmarts
{
    /// <summary>
    /// Route that limits how many requests each caller may send in a time span.
    /// </summary>
    public static IRoute Limited(this IRoute route, int requests, TimeSpan span) =>
        new Limited(requests, span, route);
}
