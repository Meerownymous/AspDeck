namespace AspDeck.Pipe;

/// <summary>
/// Pipe made of a function.
/// </summary>
public sealed class AsPipe<TPayload>(Func<TPayload,TPayload> yielded) : IPipe<TPayload>
{
    public TPayload Yield(TPayload payload) => yielded(payload);
}

/// <summary>
/// Pipe made of a function.
/// </summary>
public static class AsPipe
{
    /// <summary>
    /// Pipe made of a function.
    /// </summary>
    public static AsPipe<TPayload> _<TPayload>(Func<TPayload, TPayload> yielded) => new(yielded);
}