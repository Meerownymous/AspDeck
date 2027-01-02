namespace AspDeck;

/// <summary>
/// Named turns that only one holder can have at a time, each for a limited time.
/// </summary>
public interface ITurns
{
    /// <summary>
    /// Takes the turn for the given span from now on, and says whether the holder got it.
    /// </summary>
    // The holder can take it again, and a span of zero gives it back.
    Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default);
}
