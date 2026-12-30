using AspDeck.Check;
using AspDeck.Feature;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a health answer.
/// </summary>
public static class HealthSmarts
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
