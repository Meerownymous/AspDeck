using AspDeck.Feature;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Check;

/// <summary>
/// Health check with the name that the log shows.
/// </summary>
public sealed class NamedCheck(string name, IHealthCheck check) : FeatureEnvelope<HealthCheckServiceOptions>(
    (options, _) =>
        options.Registrations.Add(new HealthCheckRegistration(name, check, HealthStatus.Unhealthy, []))
)
{
    /// <summary>
    /// Named check made of a function that gets a cancellation signal.
    /// </summary>
    public NamedCheck(string name, Func<CancellationToken, Task<bool>> isHealthy) : this(
        name,
        new AsHealthCheck(isHealthy)
    )
    { }

    /// <summary>
    /// Named check made of a function that gets no cancellation signal.
    /// </summary>
    public NamedCheck(string name, Func<Task<bool>> isHealthy) : this(name, new AsHealthCheck(isHealthy))
    { }

    /// <summary>
    /// Named check made of a synchronous function.
    /// </summary>
    public NamedCheck(string name, Func<bool> isHealthy) : this(name, new AsHealthCheck(isHealthy))
    { }
}
