namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method with four request values has finished.
/// </summary>
public sealed class OutcomelessHttpAnswer<T0, T1, T2, T3>(
    IRequestValue<(T0, T1, T2, T3)> values,
    Func<T0, T1, T2, T3, CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomelessHttpAnswer<(T0, T1, T2, T3)>(
        values,
        (taken, cancel) => work(taken.Item1, taken.Item2, taken.Item3, taken.Item4, cancel),
        answer
    )
)
{
    /// <summary>
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3)> values, Func<T0, T1, T2, T3, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, _) => work(first, second, third, fourth),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3)> values, Action<T0, T1, T2, T3> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, _) =>
        {
            work(first, second, third, fourth);
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
