namespace AspDeck;

/// <summary>
/// Turns that one holder at a time has, each under a name and for a span of time.
/// </summary>
public interface ITurns
{
    /// <summary>
    /// Takes the turn for the span from now, and tells whether the holder has it.
    /// </summary>
    // It is free if no one took it, or if its span is over.
    // One of several holders who ask at once gets it.
    // The holder who has it gets it again, and the new span replaces the old one.
    // A span of zero gives it back.
    Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default);
}
