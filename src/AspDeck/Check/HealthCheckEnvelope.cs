using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Check;

/// <summary>
/// Health check that is made of the given function.
/// </summary>
public abstract class HealthCheckEnvelope(
    Func<HealthCheckContext, CancellationToken, Task<HealthCheckResult>> result
) : IHealthCheck
{
    /// <summary>
    /// Health check that fails if the function returns false.
    /// </summary>
    public HealthCheckEnvelope(Func<CancellationToken, Task<bool>> isHealthy) : this(async (context, cancel) =>
        await isHealthy(cancel)
            ? HealthCheckResult.Healthy()
            : new HealthCheckResult(context.Registration.FailureStatus, "The check answers false.")
    )
    { }

    /// <summary>
    /// Health check that gets no cancellation signal.
    /// </summary>
    public HealthCheckEnvelope(Func<Task<bool>> isHealthy) : this(_ => isHealthy())
    { }

    /// <summary>
    /// Health check that answers synchronously.
    /// </summary>
    public HealthCheckEnvelope(Func<bool> isHealthy) : this(_ => Task.FromResult(isHealthy()))
    { }

    /// <summary>
    /// Health check that behaves like the given object.
    /// </summary>
    public HealthCheckEnvelope(IHealthCheck inner) : this(inner.CheckHealthAsync)
    { }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        result(context, cancellationToken);
}
