namespace AspDeck.Check;

/// <summary>
/// Health check made of a function.
/// </summary>
public sealed class AsHealthCheck(Func<CancellationToken, Task<bool>> isHealthy) : HealthCheckEnvelope(isHealthy)
{
    /// <summary>
    /// Health check that gets no cancellation signal.
    /// </summary>
    public AsHealthCheck(Func<Task<bool>> isHealthy) : this(_ => isHealthy())
    { }

    /// <summary>
    /// Health check that answers synchronously.
    /// </summary>
    public AsHealthCheck(Func<bool> isHealthy) : this(_ => Task.FromResult(isHealthy()))
    { }
}
