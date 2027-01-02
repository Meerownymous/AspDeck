namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Database that can be asked if it answers.
/// </summary>
public interface IDatabase
{
    /// <summary>
    /// Ends when the database has answered.
    /// </summary>
    Task Ping(CancellationToken cancel);
}
