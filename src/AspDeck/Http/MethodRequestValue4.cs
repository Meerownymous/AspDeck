namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes four values from a request.
/// </summary>
public sealed class MethodRequestValue<T0, T1, T2, T3, TOutcome>(
    IRequestValue<(T0, T1, T2, T3)> values,
    Func<T0, T1, T2, T3, CancellationToken, Task<TOutcome>> valuesAsOutcome
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<(T0, T1, T2, T3), TOutcome>(
        values,
        (taken, cancel) => valuesAsOutcome(taken.Item1, taken.Item2, taken.Item3, taken.Item4, cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that can't be cancelled.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2, T3)> values, Func<T0, T1, T2, T3, Task<TOutcome>> valuesAsOutcome) : this(
        values,
        (first, second, third, fourth, _) => valuesAsOutcome(first, second, third, fourth)
    )
    { }

    /// <summary>
    /// Outcome of a synchronous method.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2, T3)> values, Func<T0, T1, T2, T3, TOutcome> valuesAsOutcome) : this(
        values,
        (first, second, third, fourth, _) =>
            Task.FromResult(
                valuesAsOutcome(first, second, third, fourth)
            )
    )
    { }
}
