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
/// Number of requests that each caller may send in a span of time.
/// </summary>
// A caller is the user the login of the route knows, else the IP address. An IPv6 network of 64 bits is one address.
// A request beyond the limit gets 429, and its header Retry-After has the seconds until the next span.
// Once an address has used up its limit, nobody there gets to the login before the next span,
// unless an AddressLimitBypass lets its users pass.
// Files, the path of a Health and what AllowedOrigins or Https answer count for nobody.
// It throws as it is configured without a number and a span above zero, or if the app has another one.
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
    /// Limit by the clock of the machine.
    /// </summary>
    public RequestLimit(int requests, TimeSpan span, params LimitFeature[] features) : this(
        requests,
        span,
        TimeProvider.System,
        features
    )
    { }

    /// <summary>
    /// The given limit with further features.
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
