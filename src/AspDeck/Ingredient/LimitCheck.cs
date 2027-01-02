using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using AspDeck.Limit;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 429 to a caller who has used up a limit of the app or of the route.
/// </summary>
// A caller is the user that the login of the route knows, otherwise the IP address. A 64-bit IPv6 network counts as one
// address. A request counts for each of its limits, even if one of them refuses it. Retry-After gives the longest wait. An
// address that has used up its requests and login checks can't reach a login until the next time span. A request waits
// while running login checks from its address could still use up the rest of the limit.
public sealed class LimitCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.RequestLimit,
        app =>
        {
            var appLimits =
                app.Services
                    .GetKeyedServices<CallerLimit>(typeof(RequestLimit))
                    .ToArray();
            app.Use((HttpContext request, RequestDelegate next) =>
                Limits(request, appLimits) is { Length: > 0 } limits
                    ? PassOrRefuse(request, next, limits)
                    : next(request)
            );
        }
    )
)
{
    private const int NETWORK_BYTES = 8;

    private static CallerLimit[] Limits(HttpContext request, CallerLimit[] appLimits) =>
        request.GetEndpoint() is Endpoint route
            ? LimitsOfRoute(route.Metadata, appLimits)
            : appLimits;

    private static CallerLimit[] LimitsOfRoute(EndpointMetadataCollection metadata, CallerLimit[] appLimits) =>
        AllowsLimit(metadata)
            ? AllLimits(appLimits, metadata.GetOrderedMetadata<CallerLimit>())
            : [];

    private static bool AllowsLimit(EndpointMetadataCollection metadata) =>
        metadata
            .GetOrderedMetadata<LimitRule>()
            .All(rule => rule.AllowsLimit);

    private static CallerLimit[] AllLimits(CallerLimit[] appLimits, IReadOnlyList<CallerLimit> routeLimits) =>
        routeLimits.Count > 0 ? [.. appLimits, .. routeLimits] : appLimits;

    private static async Task PassOrRefuse(HttpContext request, RequestDelegate next, CallerLimit[] limits)
    {
        var (callerName, refusals) = await CountRequest(request, limits);
        if (refusals.Length == 0)
            await next(request);
        else
            Refuse(request, callerName, refusals);
    }

    private static async Task<(string CallerName, RateLimitLease[] Refusals)> CountRequest(
        HttpContext request,
        CallerLimit[] limits
    )
    {
        var address = AddressName(request.Connection);
        var places = new List<(PartitionedRateLimiter<string> Limiter, RateLimitLease Lease)>();
        try
        {
            foreach (var limit in limits.TakeWhile(_ => places.All(place => place.Lease.IsAcquired)))
                places.Add(
                    await CheckPlace(limit, address, request.RequestAborted)
                );
            var mayCheckLogin = places.All(place => place.Lease.IsAcquired);
            var usedUpLimits =
                limits
                    .Where(limit => places.Any(place => place.Limiter == limit.LoginChecks))
                    .ToArray();
            var callerName = mayCheckLogin ? await UserOrAddress(request, address, limits, usedUpLimits) : address;
            var refusals =
                limits
                    .Select(limit => limit.Requests.AttemptAcquire(callerName))
                    .Where(lease => lease.IsAcquired is false)
                    .ToArray();
            if (mayCheckLogin && refusals.Length > 0 && usedUpLimits.Length > 0 && await ChecksLogin(request))
                CountLoginCheck(usedUpLimits, address);
            return (callerName, refusals);
        }
        finally
        {
            foreach (var place in places)
                place.Lease.Dispose();
        }
    }

    private static async Task<(PartitionedRateLimiter<string> Limiter, RateLimitLease Lease)> CheckPlace(
        CallerLimit limit,
        string address,
        CancellationToken cancel
    )
    {
        var lease = await limit.Requests.AcquireAsync(address, 1, cancel);
        return
            lease.IsAcquired
                ? (limit.Requests, lease)
                : (limit.LoginChecks, await limit.LoginChecks.AcquireAsync(address, 1, cancel));
    }

    private static async Task<string> UserOrAddress(
        HttpContext request,
        string address,
        CallerLimit[] limits,
        CallerLimit[] usedUpLimits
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
            CountLoginCheck(usedUpLimits, address);
            foreach (var limit in limits)
                limit.Requests.AttemptAcquire(address);
            throw;
        }
    }

    private static void CountLoginCheck(CallerLimit[] usedUpLimits, string address)
    {
        foreach (var limit in usedUpLimits)
            limit.LoginChecks.AttemptAcquire(address);
    }

    private static async Task<bool> ChecksLogin(HttpContext request)
    {
        var routeSchemes =
            await new RouteSchemes(request)
                .ToArrayAsync();
        return routeSchemes.Length > 0 || await BringsAppLogin(request);
    }

    private static async Task<bool> BringsAppLogin(HttpContext request)
    {
        var logins = new List<AuthenticateResult>();
        await foreach (var scheme in new AppSchemes(request.RequestServices))
            logins.Add(
                await request.AuthenticateAsync(scheme)
            );
        return logins.Any(login => login.None is false);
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

    private static void Refuse(HttpContext request, string callerName, RateLimitLease[] refusals)
    {
        request.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        request.Response.Headers.RetryAfter = $"{refusals.Max(SecondsToWait):F0}";
        if (refusals.Any(IsFirstOfSpan))
            LogRefusal(request, callerName);
    }

    private static void LogRefusal(HttpContext request, string callerName)
    {
        var log = request.RequestServices.GetRequiredService<ILogger<RequestLimit>>();
        if (RedactsLog(request.RequestServices))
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

    private static bool RedactsLog(IServiceProvider services) =>
        services
            .GetRequiredService<IServiceProviderIsKeyedService>()
            .IsKeyedService(typeof(ILoggerFactory), typeof(RedactedLog));

    private static string CallerKind(string callerName) =>
        new[] { "user", "address" }
            .Where(callerName.StartsWith)
            .FirstOrDefault("sender");

    private static double SecondsToWait(RateLimitLease refusal)
    {
        refusal.TryGetMetadata(MetadataName.RetryAfter, out var remaining);
        return Math.Ceiling(remaining.TotalSeconds);
    }

    private static bool IsFirstOfSpan(RateLimitLease refusal) =>
        refusal.TryGetMetadata(MetadataName.ReasonPhrase, out var _);
}
