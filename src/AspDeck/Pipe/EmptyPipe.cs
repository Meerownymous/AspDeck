namespace AspDeck.Pipe;

/// <summary>
/// Pipe that changes nothing.
/// </summary>
public sealed class EmptyPipe<TPayload>() : PipeEnvelope<TPayload>(
    new AsPipe<TPayload>(payload => payload)    
)
{ }