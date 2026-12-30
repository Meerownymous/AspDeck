namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes no value from a request.
/// </summary>
public sealed class MethodRequestValue<TOutcome>(
    Func<CancellationToken, Task<TOutcome>> outcome
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<ValueTuple, TOutcome>(
        new EmptyRequestValue(),
        (_, cancel) => outcome(cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that can't be cancelled.
    /// </summary>
    public MethodRequestValue(Func<Task<TOutcome>> outcome) : this(
        _ => outcome()
    )
    { }

    /// <summary>
    /// Outcome of a synchronous method.
    /// </summary>
    public MethodRequestValue(Func<TOutcome> outcome) : this(
        _ => Task.FromResult(outcome())
    )
    { }
}
