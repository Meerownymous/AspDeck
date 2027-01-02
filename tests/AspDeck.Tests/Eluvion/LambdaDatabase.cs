namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Database that answers like the given function.
/// </summary>
public sealed class LambdaDatabase(Func<CancellationToken, Task> ping) : IDatabase
{
    public Task Ping(CancellationToken cancel) => ping(cancel);
}
