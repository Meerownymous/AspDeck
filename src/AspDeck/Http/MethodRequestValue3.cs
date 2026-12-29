namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes three values of a request.
/// </summary>
public sealed class MethodRequestValue<T0, T1, T2, TOutcome>(
    IRequestValue<(T0, T1, T2)> values,
    Func<T0, T1, T2, CancellationToken, Task<TOutcome>> valuesAsOutcome
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<(T0, T1, T2), TOutcome>(
        values,
        (taken, cancel) => valuesAsOutcome(taken.Item1, taken.Item2, taken.Item3, cancel)
    )
)
{
    /// <summary>
    /// Outcome of a method that no one can cancel.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2)> values, Func<T0, T1, T2, Task<TOutcome>> valuesAsOutcome) : this(
        values,
        (first, second, third, _) => valuesAsOutcome(first, second, third)
    )
    { }

    /// <summary>
    /// Outcome of a method that answers at once.
    /// </summary>
    public MethodRequestValue(IRequestValue<(T0, T1, T2)> values, Func<T0, T1, T2, TOutcome> valuesAsOutcome) : this(
        values,
        (first, second, third, _) =>
            Task.FromResult(
                valuesAsOutcome(first, second, third)
            )
    )
    { }
}
