using Tonga.Enumerable;

namespace AspDeck.Pipe;

/// <summary>
/// Several pipes as one, in the given order.
/// </summary>
public sealed class JoinedPipe<TPayload>(IEnumerable<IPipe<TPayload>> pipes) : PipeEnvelope<TPayload>(
    new AsPipe<TPayload>(payload =>
    {
        foreach (var pipe in pipes)
            payload = pipe.Yield(payload);
        return payload;
    })
)
{
    /// <summary>
    /// Several pipes as one, listed one by one.
    /// </summary>
    public JoinedPipe(params IPipe<TPayload>[] pipes) : this(pipes.AsEnumerable())
    { }
}

/// <summary>
/// Several pipes as one, in the given order.
/// </summary>
public static class JoinedPipe
{
    /// <summary>
    /// Several pipes as one, in the given order.
    /// </summary>
    public static JoinedPipe<TPayload> _<TPayload>(IEnumerable<IPipe<TPayload>> pipes) => new(pipes);
}