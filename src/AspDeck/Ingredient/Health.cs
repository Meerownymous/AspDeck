using AspDeck.Check;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Template;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DotNetHealthCheck = Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck;

namespace AspDeck.Ingredient;

/// <summary>
/// Answer at /health, open to everyone: 200, or 503 while a check fails.
/// </summary>
// A check that throws or takes longer than three seconds fails. The log names it and the reason.
// The checks an app adds by AddHealthChecks of ASP.NET count too, and may set a time limit of their own.
// A Degraded of ASP.NET gets 200.
// An app does not start with a second one, with two checks of one name, or with a route for GET or HEAD at /health.
public sealed class Health(params IHealthCheck[] checks) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "answer at /health",
        nameof(Health),
        new AsIngredient(
            builder =>
                AddChecks(
                    builder.Services.AddHealthChecks(),
                    checks
                ),
            Place.Health,
            app =>
            {
                app.Use(next =>
                {
                    RefuseSamePath(app.Services.GetRequiredService<EndpointDataSource>());
                    return next;
                });
                app.MapWhen(IsForHealth, health => health.UseHealthChecks(""));
            }
        )
    )
)
{
    private const string PATH = "/health";
    private const int LIMIT_SECONDS = 3;

    /// <summary>
    /// Answer with one check, made of a function.
    /// </summary>
    public Health(string name, Func<CancellationToken, Task<bool>> isHealthy) : this(new AsHealthCheck(name, isHealthy))
    { }

    /// <summary>
    /// Answer with one check, made of a function that answers at once.
    /// </summary>
    public Health(string name, Func<bool> isHealthy) : this(new AsHealthCheck(name, isHealthy))
    { }

    private static void AddChecks(IHealthChecksBuilder health, IHealthCheck[] checks)
    {
        foreach (var check in checks)
            health.AddCheck(check.Name(), new ResultGivingHealthCheck(check));
        health.Services.PostConfigure<HealthCheckServiceOptions>(options =>
        {
            foreach (var registration in options.Registrations)
                LimitTime(registration);
        });
    }

    private static void LimitTime(HealthCheckRegistration registration)
    {
        var servicesAsCheck = registration.Factory;
        registration.Factory = services =>
            new TimeLimitedHealthCheck(() => servicesAsCheck(services));
        if (registration.Timeout == Timeout.InfiniteTimeSpan)
            registration.Timeout = TimeSpan.FromSeconds(LIMIT_SECONDS);
    }

    private static bool IsForHealth(HttpContext request) =>
        (HttpMethods.IsGet(request.Request.Method) || HttpMethods.IsHead(request.Request.Method))
        && request.Request.Path.StartsWithSegments(PATH, out var rest)
        && rest.Value is "" or "/";

    private static void RefuseSamePath(EndpointDataSource routes)
    {
        foreach (
            var route in
            routes.Endpoints
                .OfType<RouteEndpoint>()
                .Where(AnswersSamePath)
                .Take(1)
        )
            throw new InvalidOperationException(
                $"The route {route.DisplayName} answers {PATH}, and {nameof(Health)} answers it first. "
                + $"Name another path for the route, or remove {nameof(Health)}."
            );
    }

    private static bool AnswersSamePath(RouteEndpoint route) =>
        $"/{route.RoutePattern.RawText}"
            .Replace("//", "/")
            .StartsWith(PATH, StringComparison.OrdinalIgnoreCase)
        && new TemplateMatcher(
            new RouteTemplate(route.RoutePattern),
            new RouteValueDictionary(route.RoutePattern.Defaults)
        ).TryMatch(PATH, new RouteValueDictionary())
        && route.Metadata
            .OfType<IHttpMethodMetadata>()
            .All(metadata =>
                metadata.HttpMethods.Count == 0
                || metadata.HttpMethods.Any(method => HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
            );

    private sealed class ResultGivingHealthCheck(IHealthCheck check) : DotNetHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancel) =>
            await check.IsHealthy(cancel)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("The check answers false.");
    }

    private sealed class TimeLimitedHealthCheck(Func<DotNetHealthCheck> inner) : DotNetHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancel) =>
            Task.Run(
                () =>
                    inner()
                        .CheckHealthAsync(context, cancel),
                cancel
            ).WaitAsync(cancel);
    }
}
