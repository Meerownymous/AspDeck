using AspDeck.Ingredient;
using AspDeck.Limit;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Routes that share one number of requests that each caller may send in a span of time.
/// </summary>
// A caller is the user the login of the route knows, else the IP address. A request beyond the limit gets 429.
// A request counts for each limit around its route and for the RequestLimit of the app, also if one of them refuses it.
// The routes of a login stand outside, so its paths do not count here.
public sealed class Limited(int requests, TimeSpan span, TimeProvider clock, params IRoute[] routes) : RouteEnvelope(
    builder =>
    {
        new VerifiedLimit(nameof(Limited), requests, span)
            .Configure(builder);
        new JoinedRoute(routes)
            .Configure(builder);
    },
    endpoints =>
        new JoinedRoute(routes)
            .Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(
                        new CallerLimit(
                            new FixedSpanRateLimiter(requests, span, clock),
                            new FixedSpanRateLimiter(NO_LOGIN_CHECKS, span, clock)
                        )
                    )
            )
)
{
    private const int NO_LOGIN_CHECKS = 0;

    /// <summary>
    /// Limited routes by the clock of the machine.
    /// </summary>
    public Limited(int requests, TimeSpan span, params IRoute[] routes) : this(
        requests,
        span,
        TimeProvider.System,
        routes
    )
    { }
}
