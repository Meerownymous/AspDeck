namespace AspDeck.Pipe;

/// <summary>
/// Pipe that behaves as the given one.
/// </summary>
public abstract class PipeEnvelope<TPayload>(IPipe<TPayload> inner) : IPipe<TPayload>
{
    public TPayload Yield(TPayload payload) => inner.Yield(payload);
}