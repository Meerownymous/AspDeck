namespace AspDeck.Pipe;

/// <summary>
/// Pipe that changes a payload only if a condition holds.
/// </summary>
public sealed class ConditionalPipe<TPayload>(
    Func<TPayload, bool> condition, 
    IPipe<TPayload> inner
) : PipeEnvelope<TPayload>(
    new AsPipe<TPayload>(
        payload => condition(payload) 
        ? inner.Yield(payload)
        : payload
    )
)
{ }