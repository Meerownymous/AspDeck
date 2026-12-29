using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using AspDeck.Limit;
using AspDeck.Login;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Number of requests that each caller may send in a span of time.
/// </summary>
// A caller is the user the login of the route knows, else the IP address. An IPv6 network of 64 bits is one address.
// A request beyond the limit gets 429, and its header Retry-After has the seconds until the next span.
// Once an address has used up its limit, nobody there gets to the login before the next span.
// Files, /health and what AllowedOrigins or Https answer count for nobody.
// It throws as it is configured without a number and a span above zero, or if the app has another one.
public sealed class RequestLimit(int requests, TimeSpan span, TimeProvider clock) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "limit of requests",
        nameof(RequestLimit),
        new AsIngredient(
            builder =>
            {
                RefuseUselessLimit(requests, span);
                builder.Services.AddKeyedSingleton<string>(typeof(RequestLimit), "Retry-After");
            },
            Place.RequestLimit,
            app =>
                AddLimit(
                    app,
                    new FixedSpanRateLimiter(requests, span, clock)
                )
        )
    )
)
{
    private const int NETWORK_BYTES = 8;

    /// <summary>
    /// Limit by the clock of the machine.
    /// </summary>
    public RequestLimit(int requests, TimeSpan span) : this(requests, span, TimeProvider.System)
    { }

    private static void RefuseUselessLimit(int requests, TimeSpan span)
    {
        if (requests < 1 || span <= TimeSpan.Zero)
            throw new InvalidOperationException(
                $"The {nameof(RequestLimit)} allows {requests} requests in {span}. "
                + "It needs one request at least, and a span above zero."
            );
    }

    private static void AddLimit(WebApplication app, PartitionedRateLimiter<string> limiter) =>
        app.Use(async (HttpContext request, RequestDelegate next) =>
            {
                var address = AddressName(request.Connection);
                var callerName =
                    limiter
                        .AttemptAcquire(address, 0)
                        .IsAcquired
                            ? await UserOrAddress(request, address, limiter)
                            : address;
                using var lease = limiter.AttemptAcquire(callerName);
                if (lease.IsAcquired)
                    await next(request);
                else
                    Refuse(request, callerName, lease);
            }
        );

    private static async Task<string> UserOrAddress(
        HttpContext request,
        string address,
        PartitionedRateLimiter<string> limiter
    )
    {
        try
        {
            return
                new LoggedInUsers(
                    new ClaimsPrincipal(
                        await new RequestIdentities(request)
                            .ToArrayAsync()
                    ),
                    request
                ).Select(user => $"user {user.Id}")
                    .FirstOrDefault(address);
        }
        catch
        {
            limiter.AttemptAcquire(address);
            throw;
        }
    }

    private static string AddressName(ConnectionInfo connection) =>
        new[] { connection.RemoteIpAddress }
            .OfType<IPAddress>()
            .Select(address => $"address {Network(address)}")
            .FirstOrDefault("sender without an address");

    private static string Network(IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetworkV6 && address.IsIPv4MappedToIPv6 is false
            ? $"{new IPAddress([.. address.GetAddressBytes()[..NETWORK_BYTES], .. new byte[NETWORK_BYTES]])}/64"
            : $"{address.MapToIPv4()}";

    private static void Refuse(HttpContext request, string callerName, RateLimitLease lease)
    {
        lease.TryGetMetadata(MetadataName.RetryAfter, out var remaining);
        request.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        request.Response.Headers.RetryAfter = $"{Math.Ceiling(remaining.TotalSeconds):F0}";
        if (IsFirstOfSpan(lease))
            LogRefusal(request, callerName);
    }

    private static void LogRefusal(HttpContext request, string callerName)
    {
        var log = request.RequestServices.GetRequiredService<ILogger<RequestLimit>>();
        if (HidesPersonalData(request.RequestServices))
            log.LogInformation(
                "One {Caller} has used up its limit and gets 429 for the next {Seconds} seconds.",
                CallerKind(callerName),
                $"{request.Response.Headers.RetryAfter}"
            );
        else
            log.LogInformation(
                "The {Caller} has used up its limit and gets 429 for the next {Seconds} seconds.",
                callerName,
                $"{request.Response.Headers.RetryAfter}"
            );
    }

    private static bool HidesPersonalData(IServiceProvider services) =>
        services
            .GetRequiredService<IServiceProviderIsKeyedService>()
            .IsKeyedService(typeof(ILoggerFactory), typeof(LogWithoutPersonalData));

    private static string CallerKind(string callerName) =>
        new[] { "user", "address" }
            .Where(callerName.StartsWith)
            .FirstOrDefault("sender");

    private static bool IsFirstOfSpan(RateLimitLease refusal) =>
        refusal.TryGetMetadata(MetadataName.ReasonPhrase, out var _);
}
