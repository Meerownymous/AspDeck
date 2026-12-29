namespace AspDeck.Check;

/// <summary>
/// Health check that is made of the given functions.
/// </summary>
public abstract class HealthCheckEnvelope(
    Func<string> name,
    Func<CancellationToken, Task<bool>> isHealthy
) : IHealthCheck
{
    /// <summary>
    /// Health check that behaves as the given object.
    /// </summary>
    public HealthCheckEnvelope(IHealthCheck inner) : this(inner.Name, inner.IsHealthy)
    { }

    public string Name() => name();

    public Task<bool> IsHealthy(CancellationToken cancel = default) => isHealthy(cancel);
}
