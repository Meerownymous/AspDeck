namespace AspDeck.Pipe;

/// <summary>
/// Pipe made of a function.
/// </summary>
public sealed class AsPipe<TPayload>(Func<TPayload,TPayload> pushed) : IPipe<TPayload>
{
    public TPayload Push(TPayload payload) => pushed(payload);
}

/// <summary>
/// Pipe made of a function.
/// </summary>
public static class AsPipe
{
    /// <summary>
    /// Pipe made of a function.
    /// </summary>
    public static AsPipe<TPayload> _<TPayload>(Func<TPayload, TPayload> pushed) => new(pushed);
}