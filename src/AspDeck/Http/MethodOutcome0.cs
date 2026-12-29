namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes no value of a request.
/// </summary>
public sealed class MethodOutcome<TOutcome>(
    Func<CancellationToken, Task<TOutcome>> outcome
) : RequestValueEnvelope<TOutcome>(
    new MethodOutcome<ValueTuple, TOutcome>(
        new EmptyRequestValue(),
        (_, cancel) => outcome(cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that no one can cancel.
    /// </summary>
    public MethodOutcome(Func<Task<TOutcome>> outcome) : this(
        _ => outcome()
    )
    { }

    /// <summary>
    /// Outcome of a method that answers at once.
    /// </summary>
    public MethodOutcome(Func<TOutcome> outcome) : this(
        _ => Task.FromResult(outcome())
    )
    { }
}
