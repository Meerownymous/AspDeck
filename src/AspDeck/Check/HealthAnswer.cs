using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Check;

/// <summary>
/// Answer that tells whether an app works: 200, or 503 while a check fails.
/// </summary>
// A check fails if it throws or takes longer than three seconds. The log names the check and the reason. Requests that come
// at the same time share one run. A check that hangs doesn't start again until it ends. Checks that an app adds with
// AddHealthChecks of ASP.NET count in every answer, and they may set their own time limit. The ASP.NET status Degraded gets
// 200. On a Get, it answers HEAD too. No description of the API shows it. The app doesn't start if two checks have the same
// name, or if another route has the same path.
public sealed class HealthAnswer(
    IFeature<HealthCheckServiceOptions>[] checks,
    params IFeature<HealthCheckRegistration>[] features
) : HttpAnswerEnvelope(
    () => WriteStatus,
    endpoint =>
        endpoint
            .ExcludeFromDescription()
            .WithMetadata(new PathOwner("a health answer"))
            .Add(route =>
                {
                    AnswerHead(route.Metadata);
                    route.Metadata.Add(SharedRun(route.ApplicationServices, checks, features));
                }
            )
)
{
    private const int LIMIT_SECONDS = 3;

    private readonly IFeature<HealthCheckServiceOptions>[] checks = checks;
    private readonly IFeature<HealthCheckRegistration>[] features = features;

    /// <summary>
    /// Health answer that gives each check three seconds.
    /// </summary>
    public HealthAnswer(params IFeature<HealthCheckServiceOptions>[] checks) : this(checks, features: [])
    { }

    /// <summary>
    /// The given health answer with further features for each check.
    /// </summary>
    public HealthAnswer(HealthAnswer answer, params IFeature<HealthCheckRegistration>[] features) : this(
        answer.checks,
        [.. answer.features, .. features]
    )
    { }

    private sealed record StatusRun(Func<Task<HealthStatus>> Status);

    private static void AnswerHead(IList<object> metadata)
    {
        foreach (var methods in
            metadata
                .OfType<IHttpMethodMetadata>()
                .Where(methods => methods.HttpMethods.Any(HttpMethods.IsGet))
                .ToArray()
        )
        {
            metadata.Remove(methods);
            metadata.Add(new HttpMethodMetadata([.. methods.HttpMethods, HttpMethods.Head]));
        }
    }

    private static HealthCheckService CheckService(
        IServiceProvider services,
        IFeature<HealthCheckServiceOptions>[] checks,
        IFeature<HealthCheckRegistration>[] features
    )
    {
        var environment = services.GetRequiredService<IHostEnvironment>();
        var options = new HealthCheckServiceOptions();
        new JoinedFeature<HealthCheckServiceOptions>(checks)
            .Configure(options, environment);
        var health =
            new ServiceCollection()
                .AddSingleton(services.GetRequiredService<ILoggerFactory>())
                .AddLogging()
                .AddHealthChecks();
        foreach (var check in
            options.Registrations.Concat(
                services
                    .GetRequiredService<IOptions<HealthCheckServiceOptions>>()
                    .Value
                    .Registrations
            )
        )
            health.Add(LimitedCheck(check, features, services, environment));
        return
            health.Services
                .BuildServiceProvider()
                .GetRequiredService<HealthCheckService>();
    }

    private static HealthCheckRegistration LimitedCheck(
        HealthCheckRegistration check,
        IFeature<HealthCheckRegistration>[] features,
        IServiceProvider services,
        IHostEnvironment environment
    )
    {
        var limited =
            new HealthCheckRegistration(
                check.Name,
                new OverlapRefusingHealthCheck(new ScopedHealthCheck(check, services)),
                check.FailureStatus,
                check.Tags,
                TimeSpan.FromSeconds(LIMIT_SECONDS)
            );
        new JoinedFeature<HealthCheckRegistration>(features)
            .Configure(limited, environment);
        if (check.Timeout > TimeSpan.Zero)
            limited.Timeout = check.Timeout;
        return limited;
    }

    private static StatusRun SharedRun(
        IServiceProvider services,
        IFeature<HealthCheckServiceOptions>[] checks,
        IFeature<HealthCheckRegistration>[] features
    )
    {
        var service = CheckService(services, checks, features);
        var runs = new ConcurrentDictionary<HealthCheckService, Lazy<Task<HealthStatus>>>();
        return
            new(() =>
                runs
                    .GetOrAdd(
                        service,
                        _ => new Lazy<Task<HealthStatus>>(() => StatusOfRun(service, runs))
                    ).Value
            );
    }

    private static async Task<HealthStatus> StatusOfRun(
        HealthCheckService service,
        ConcurrentDictionary<HealthCheckService, Lazy<Task<HealthStatus>>> runs
    )
    {
        try
        {
            return (await service.CheckHealthAsync(CancellationToken.None)).Status;
        }
        finally
        {
            runs.TryRemove(service, out var _);
        }
    }

    private static async Task WriteStatus(HttpContext request)
    {
        var status =
            await Run(request)
                .Status()
                .WaitAsync(request.RequestAborted);
        await Write(request.Response, status);
    }

    private static StatusRun Run(HttpContext request) =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .Select(route => route.Metadata.GetRequiredMetadata<StatusRun>())
            .Single();

    private static Task Write(HttpResponse response, HealthStatus status)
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
public static partial class HealthAnswerSmarts
{
    /// <summary>
    /// Health answer whose checks fail if they take longer than the given time.
    /// </summary>
    // An ASP.NET check that has its own time limit keeps it.
    public static HealthAnswer Within(this HealthAnswer answer, TimeSpan limit) =>
        new HealthAnswer(answer, new HealthCheckTimeout(limit));
}
