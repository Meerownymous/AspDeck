namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes two values of a request.
/// </summary>
public sealed class MethodRequestValue<T0, T1, TOutcome>(
    IRequestValue<(T0, T1)> values,
    Func<T0, T1, CancellationToken, Task<TOutcome>> valuesAsOutcome
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<(T0, T1), TOutcome>(
        values,
        (taken, cancel) => valuesAsOutcome(taken.Item1, taken.Item2, cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that no one can cancel.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1)> values, Func<T0, T1, Task<TOutcome>> valuesAsOutcome) : this(
        values,
        (first, second, _) => valuesAsOutcome(first, second)
    )
    { }

    /// <summary>
    /// Outcome of a method that answers at once.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1)> values, Func<T0, T1, TOutcome> valuesAsOutcome) : this(
        values,
        (first, second, _) =>
            Task.FromResult(
                valuesAsOutcome(first, second)
            )
    )
    { }
}
