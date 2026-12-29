using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using AspDeck.Limit;
using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 429 to a caller who has used up a limit of the app or of the route.
/// </summary>
// A caller is the user the login of the route knows, else the IP address. An IPv6 network of 64 bits is one address.
// A request counts for each of its limits, also if one of them refuses it. Retry-After names the longest wait.
// An address that has used up its requests and login checks reaches no login until the next span.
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
        && route.Metadata.GetOrderedMetadata<CallerLimit>() is { Count: > 0 } routeLimits
            ? [.. appLimits, .. routeLimits]
            : appLimits;

    private static async Task PassOrRefuse(HttpContext request, RequestDelegate next, CallerLimit[] limits)
    {
        var address = AddressName(request.Connection);
        var usedUpLimits =
            limits
                .Where(limit => HasPermits(limit.Requests, address) is false)
                .ToArray();
        var mayCheckLogin = usedUpLimits.All(limit => HasPermits(limit.LoginChecks, address));
        var callerName = mayCheckLogin ? await UserOrAddress(request, address, limits, usedUpLimits) : address;
        var refusals =
            limits
                .Select(limit => limit.Requests.AttemptAcquire(callerName))
                .Where(lease => lease.IsAcquired is false)
                .ToArray();
        if (refusals.Length == 0)
            await next(request);
        else
        {
            if (mayCheckLogin && usedUpLimits.Length > 0 && await ChecksLogin(request))
                CountLoginCheck(usedUpLimits, address);
            Refuse(request, callerName, refusals);
        }
    }

    private static bool HasPermits(PartitionedRateLimiter<string> limiter, string name) =>
        limiter
            .AttemptAcquire(name, 0)
            .IsAcquired;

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
