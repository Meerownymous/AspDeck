using System.Collections.Concurrent;
using AspDeck.Check;
using AspDeck.Feature;
using AspDeck.Request;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Template;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Health answer at a path, open to everyone: 200, or 503 while a check fails.
/// </summary>
// A check fails if it throws or takes longer than three seconds. The log names the check and the reason. Requests that come
// at the same time share one run. A check that hangs doesn't start again until it ends. Checks that an app adds with
// AddHealthChecks of ASP.NET count at every path, and they may set their own time limit. The ASP.NET status Degraded gets
// 200. The app doesn't start if two of these answers have the same path, if one of them has two checks with the same name,
// or if a route answers GET or HEAD at the path.
public sealed class Health(
    string path,
    HealthCheckRegistration[] checks,
    params IFeature<HealthCheckRegistration>[] features
) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        $"answer at {path.ToLowerInvariant().TrimEnd('/')}/",
        nameof(Health),
        new AsIngredient(
            Place.Health,
            app =>
            {
                foreach (var askedPath in new NormalizedPaths(path))
                    AddAnswer(
                        app,
                        askedPath,
                        CheckService(app, checks, features)
                    );
            }
        )
    )
)
{
    private const string PATH = "/health";
    private const int LIMIT_SECONDS = 3;

    private readonly string path = path;
    private readonly HealthCheckRegistration[] checks = checks;
    private readonly IFeature<HealthCheckRegistration>[] features = features;

    /// <summary>
    /// Health answer at /health.
    /// </summary>
    public Health() : this(PATH)
    { }

    /// <summary>
    /// Health answer that gives each check three seconds.
    /// </summary>
    public Health(string path, params HealthCheckRegistration[] checks) : this(path, checks, features: [])
    { }

    /// <summary>
    /// The given health answer with further checks.
    /// </summary>
    public Health(Health health, params HealthCheckRegistration[] checks) : this(
        health.path,
        [.. health.checks, .. checks],
        health.features
    )
    { }

    /// <summary>
    /// The given health answer with further features for each check.
    /// </summary>
    public Health(Health health, params IFeature<HealthCheckRegistration>[] features) : this(
        health.path,
        health.checks,
        [.. health.features, .. features]
    )
    { }

    private static HealthCheckService CheckService(
        WebApplication app,
        HealthCheckRegistration[] checks,
        IFeature<HealthCheckRegistration>[] features
    )
    {
        var health =
            new ServiceCollection()
                .AddSingleton(app.Services.GetRequiredService<ILoggerFactory>())
                .AddLogging()
                .AddHealthChecks();
        foreach (
            var check in
            checks.Concat(
                app.Services
                    .GetRequiredService<IOptions<HealthCheckServiceOptions>>()
                    .Value
                    .Registrations
            )
        )
            health.Add(LimitedCheck(check, features, app));
        return
            health.Services
                .BuildServiceProvider()
                .GetRequiredService<HealthCheckService>();
    }

    private static HealthCheckRegistration LimitedCheck(
        HealthCheckRegistration check,
        IFeature<HealthCheckRegistration>[] features,
        WebApplication app
    )
    {
        var limited =
            new HealthCheckRegistration(
                check.Name,
                new OverlapRefusingHealthCheck(new ScopedHealthCheck(check, app.Services)),
                check.FailureStatus,
                check.Tags,
                TimeSpan.FromSeconds(LIMIT_SECONDS)
            );
        new JoinedFeature<HealthCheckRegistration>(features)
            .Configure(limited, app.Environment);
        if (check.Timeout > TimeSpan.Zero)
            limited.Timeout = check.Timeout;
        return limited;
    }

    private static void AddAnswer(WebApplication app, PathString path, HealthCheckService checks)
    {
        var runs = new ConcurrentDictionary<PathString, Lazy<Task<HealthStatus>>>();
        app.Use(next =>
        {
            RefuseSamePath(app.Services.GetRequiredService<EndpointDataSource>(), path);
            return next;
        });
        app.MapWhen(
            request => IsForHealth(request.Request, path),
            health =>
                health.Run(async request =>
                    {
                        var status =
                            await SharedStatus(checks, runs, path)
                                .WaitAsync(request.RequestAborted);
                        await Answer(request.Response, status);
                    }
                )
        );
    }

    private static Task<HealthStatus> SharedStatus(
        HealthCheckService checks,
        ConcurrentDictionary<PathString, Lazy<Task<HealthStatus>>> runs,
        PathString path
    ) =>
        runs
            .GetOrAdd(
                path,
                _ => new Lazy<Task<HealthStatus>>(() => StatusOfRun(checks, runs, path))
            ).Value;

    private static async Task<HealthStatus> StatusOfRun(
        HealthCheckService checks,
        ConcurrentDictionary<PathString, Lazy<Task<HealthStatus>>> runs,
        PathString path
    )
    {
        try
        {
            return (await checks.CheckHealthAsync(CancellationToken.None)).Status;
        }
        finally
        {
            runs.TryRemove(path, out var _);
        }
    }

    private static Task Answer(HttpResponse response, HealthStatus status)
    {
        response.StatusCode =
            status == HealthStatus.Unhealthy
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status200OK;
        response.ContentType = "text/plain";
        response.Headers.CacheControl = "no-store, no-cache";
        response.Headers.Pragma = "no-cache";
        response.Headers.Expires = "Thu, 01 Jan 1970 00:00:00 GMT";
        return response.WriteAsync($"{status}");
    }

    private static bool IsForHealth(HttpRequest request, PathString path) =>
        (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        && request.Path.StartsWithSegments(path, out var rest)
        && rest.Value is "" or "/";

    private static void RefuseSamePath(EndpointDataSource routes, PathString path)
    {
        foreach (
            var route in
            routes.Endpoints
                .OfType<RouteEndpoint>()
                .Where(route => AnswersPath(route, path))
                .Take(1)
        )
            throw new InvalidOperationException(
                $"The route {route.DisplayName} answers {path}, and {nameof(Health)} answers it first. "
                + $"Name another path for the route, or remove {nameof(Health)}."
            );
    }

    private static bool AnswersPath(RouteEndpoint route, PathString path) =>
        $"/{route.RoutePattern.RawText}"
            .Replace("//", "/")
            .StartsWith($"{path}", StringComparison.OrdinalIgnoreCase)
        && new TemplateMatcher(
            new RouteTemplate(route.RoutePattern),
            new RouteValueDictionary(route.RoutePattern.Defaults)
        ).TryMatch(path, new RouteValueDictionary())
        && route.Metadata
            .OfType<IHttpMethodMetadata>()
            .All(metadata =>
                metadata.HttpMethods.Count == 0
                || metadata.HttpMethods.Any(method => HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
            );

    private sealed class ScopedHealthCheck(
        HealthCheckRegistration check,
        IServiceProvider services
    ) : HealthCheckEnvelope(async (context, cancel) =>
        {
            await using var scope = services.CreateAsyncScope();
            return await check
                .Factory(scope.ServiceProvider)
                .CheckHealthAsync(context, cancel);
        }
    );
}

/// <summary>
/// Smarts that set an option of a health answer.
/// </summary>
public static partial class HealthSmarts
{
    /// <summary>
    /// Health answer with one more check, which the log shows under the given name.
    /// </summary>
    public static Health Check(this Health health, string name, IHealthCheck check) =>
        new Health(health, new HealthCheckRegistration(name, check, HealthStatus.Unhealthy, []));

    /// <summary>
    /// Health answer with one more check, made of a function that gets a stop signal.
    /// </summary>
    public static Health Check(this Health health, string name, Func<CancellationToken, Task<bool>> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health answer with one more check, made of a function that gets no cancellation signal.
    /// </summary>
    public static Health Check(this Health health, string name, Func<Task<bool>> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health answer with one more check, made of a synchronous function.
    /// </summary>
    public static Health Check(this Health health, string name, Func<bool> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health answer whose checks fail if they take longer than the given time.
    /// </summary>
    // An ASP.NET check that has its own time limit keeps it.
    public static Health Within(this Health health, TimeSpan limit) => new Health(health, new HealthCheckTimeout(limit));
}
