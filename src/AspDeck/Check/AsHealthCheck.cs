namespace AspDeck.Check;

/// <summary>
/// Health check made of a function.
/// </summary>
public sealed class AsHealthCheck(
    string name,
    Func<CancellationToken, Task<bool>> isHealthy
) : HealthCheckEnvelope(() => name, isHealthy)
{
    /// <summary>
    /// Health check that answers at once.
    /// </summary>
    public AsHealthCheck(string name, Func<bool> isHealthy) : this(name, _ => Task.FromResult(isHealthy()))
    { }
}
