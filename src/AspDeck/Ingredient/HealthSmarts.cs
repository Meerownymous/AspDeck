using AspDeck.Check;
using AspDeck.Feature;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of an answer about the health of an app.
/// </summary>
public static class HealthSmarts
{
    /// <summary>
    /// Health with one more check, known by the name in the log.
    /// </summary>
    public static Health Check(this Health health, string name, IHealthCheck check) =>
        new Health(health, new HealthCheckRegistration(name, check, HealthStatus.Unhealthy, []));

    /// <summary>
    /// Health with one more check, made of a function that a signal stops.
    /// </summary>
    public static Health Check(this Health health, string name, Func<CancellationToken, Task<bool>> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health with one more check, made of a function without a signal.
    /// </summary>
    public static Health Check(this Health health, string name, Func<Task<bool>> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health with one more check, made of a function that answers at once.
    /// </summary>
    public static Health Check(this Health health, string name, Func<bool> isHealthy) =>
        new Health(
            health,
            new HealthCheckRegistration(name, new AsHealthCheck(isHealthy), HealthStatus.Unhealthy, [])
        );

    /// <summary>
    /// Health whose checks fail if they take longer than the span of time.
    /// </summary>
    // A check of ASP.NET with a time limit of its own keeps that one.
    public static Health Within(this Health health, TimeSpan limit) => new Health(health, new HealthCheckTimeout(limit));
}
