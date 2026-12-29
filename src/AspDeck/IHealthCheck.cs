namespace AspDeck;

/// <summary>
/// Check that tells whether something works.
/// </summary>
public interface IHealthCheck
{
    /// <summary>
    /// Name of what it checks, such as database.
    /// </summary>
    string Name();

    /// <summary>
    /// Whether it works now.
    /// </summary>
    Task<bool> IsHealthy(CancellationToken cancel = default);
}
