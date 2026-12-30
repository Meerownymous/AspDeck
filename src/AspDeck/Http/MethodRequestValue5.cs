namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes five values of a request.
/// </summary>
public sealed class MethodRequestValue<T0, T1, T2, T3, T4, TOutcome>(
    IRequestValue<(T0, T1, T2, T3, T4)> values,
    Func<T0, T1, T2, T3, T4, CancellationToken, Task<TOutcome>> valuesAsOutcome
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<(T0, T1, T2, T3, T4), TOutcome>(
        values,
        (taken, cancel) => valuesAsOutcome(taken.Item1, taken.Item2, taken.Item3, taken.Item4, taken.Item5, cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that no one can cancel.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2, T3, T4)> values, Func<T0, T1, T2, T3, T4, Task<TOutcome>> valuesAsOutcome) : this(
        values,
        (first, second, third, fourth, fifth, _) => valuesAsOutcome(first, second, third, fourth, fifth)
    )
    { }

    /// <summary>
    /// Outcome of a method that answers at once.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2, T3, T4)> values, Func<T0, T1, T2, T3, T4, TOutcome> valuesAsOutcome) : this(
        values,
        (first, second, third, fourth, fifth, _) =>
            Task.FromResult(
                valuesAsOutcome(first, second, third, fourth, fifth)
            )
    )
    { }
}
