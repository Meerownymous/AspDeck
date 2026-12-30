namespace AspDeck;

/// <summary>
/// Named turns that only one holder can have at a time, each for a limited time.
/// </summary>
public interface ITurns
{
    /// <summary>
    /// Takes the turn for the given span from now on, and says whether the holder got it.
    /// </summary>
    // The turn is free if no one has taken it, or if its span is over. If several holders ask at the same time, one of them
    // gets it. The holder who already has it gets it again, and the new span replaces the old one. A span of zero gives it
    // back.
    Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default);
}
