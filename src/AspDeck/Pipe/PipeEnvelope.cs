namespace AspDeck.Pipe;

/// <summary>
/// Pipe that behaves as the given one.
/// </summary>
public abstract class PipeEnvelope<TPayload>(IPipe<TPayload> inner) : IPipe<TPayload>
{
    public TPayload Push(TPayload payload) => inner.Push(payload);
}