using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Outcome of a method that takes a value of a request.
/// </summary>
public sealed class MethodRequestValue<T, TOutcome>(
    IRequestValue<T> value,
    Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome
) : RequestValueEnvelope<TOutcome>(
    async request =>
    {
        var taken = await value.Value(request);
        return
            await taken.Match(
                given => Outcome(valueAsOutcome, given, request.RequestAborted),
                refused => Task.FromResult<OneOf<TOutcome, RefusedRequest>>(refused)
            );
    },
    value.Configure
)
{
    /// <summary>
    /// Outcome of a method that no one can cancel.
    /// </summary>
    public MethodRequestValue(IRequestValue<T> value, Func<T, Task<TOutcome>> valueAsOutcome) : this(
        value,
        (taken, _) => valueAsOutcome(taken)
    )
    { }

    /// <summary>
    /// Outcome of a method that answers at once.
    /// </summary>
    public MethodRequestValue(IRequestValue<T> value, Func<T, TOutcome> valueAsOutcome) : this(
        value,
        (taken, _) =>
            Task.FromResult(
                valueAsOutcome(taken)
            )
    )
    { }

    private static async Task<OneOf<TOutcome, RefusedRequest>> Outcome(
        Func<T, CancellationToken, Task<TOutcome>> valueAsOutcome,
        T value,
        CancellationToken cancel
    ) => await
        valueAsOutcome(value, cancel);
}
