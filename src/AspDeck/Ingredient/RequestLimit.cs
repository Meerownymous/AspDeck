using System.Threading.RateLimiting;
using AspDeck.Feature;
using AspDeck.Limit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using LimitFeature = AspDeck.IFeature<(
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions Requests,
    System.Threading.RateLimiting.FixedWindowRateLimiterOptions LoginChecks
)>;

namespace AspDeck.Ingredient;

/// <summary>
/// Number of requests that each caller may send in a time span.
/// </summary>
// A caller is the user that the login of the route knows, otherwise the IP address. A 64-bit IPv6 network counts as one
// address. A request over the limit gets 429, and its Retry-After header gives the seconds until the next time span. When
// an address has used up its limit, nobody there reaches the login before the next time span, unless an AddressLimitBypass
// lets its users pass. Files, routes in an Unlimited, and requests that AllowedOrigins or Https answer don't count for
// anyone. It throws during configuration if the number or the time span isn't above zero, or if the app has another one.
public sealed class RequestLimit(
    int requests,
    TimeSpan span,
    TimeProvider clock,
    params LimitFeature[] features
) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "limit of requests",
        nameof(RequestLimit),
        new JoinedIngredient(
            new VerifiedLimit(nameof(RequestLimit), requests, span),
            new AsIngredient(builder =>
                builder.Services.AddKeyedSingleton<CallerLimit>(
                    typeof(RequestLimit),
                    Limit(requests, span, clock, features, builder.Environment)
                )
            )
        )
    )
)
{
    private readonly int requests = requests;
    private readonly TimeSpan span = span;
    private readonly TimeProvider clock = clock;
    private readonly LimitFeature[] features = features;

    /// <summary>
    /// Limit that uses the system clock.
    /// </summary>
    public RequestLimit(int requests, TimeSpan span, params LimitFeature[] features) : this(
        requests,
        span,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// The given limit with more features.
    /// </summary>
    public RequestLimit(RequestLimit limit, params LimitFeature[] features) : this(
        limit.requests,
        limit.span,
        limit.clock,
        [.. limit.features, .. features]
    )
    { }

    private static CallerLimit Limit(
        int requests,
        TimeSpan span,
        TimeProvider clock,
        LimitFeature[] features,
        IHostEnvironment environment
    )
    {
        var limits =
            (
                Requests: new FixedWindowRateLimiterOptions { PermitLimit = requests, Window = span },
                LoginChecks: new FixedWindowRateLimiterOptions { PermitLimit = 0, Window = span }
            );
        new JoinedFeature<(FixedWindowRateLimiterOptions Requests, FixedWindowRateLimiterOptions LoginChecks)>(features)
            .Configure(limits, environment);
        return
            new CallerLimit(
                Counts(limits.Requests, clock),
                Counts(limits.LoginChecks, clock)
            );
    }

    private static FixedSpanRateLimiter Counts(FixedWindowRateLimiterOptions limit, TimeProvider clock) =>
        new(limit.PermitLimit, limit.Window, clock);
}

/// <summary>
/// Smarts that set an option of a request limit.
/// </summary>
public static partial class RequestLimitSmarts
{
    /// <summary>
    /// Limit that lets users with a valid login pass even if their IP address has used it up.
    /// </summary>
    // Someone at that address can then try twice as many passwords per time span.
    public static RequestLimit UsersBypassAddressLimit(this RequestLimit limit) =>
        new RequestLimit(limit, new AddressLimitBypass());
}
