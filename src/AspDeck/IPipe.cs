namespace AspDeck;

/// <summary>
/// Pipe that may change what passes through it.
/// </summary>
public interface IPipe<TPayload>
{
    /// <summary>
    /// Payload as it leaves the pipe.
    /// </summary>
    TPayload Yield(TPayload payload);
}