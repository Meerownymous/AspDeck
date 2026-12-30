namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method with five request values has finished.
/// </summary>
public sealed class OutcomelessHttpAnswer<T0, T1, T2, T3, T4>(
    IRequestValue<(T0, T1, T2, T3, T4)> values,
    Func<T0, T1, T2, T3, T4, CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomelessHttpAnswer<(T0, T1, T2, T3, T4)>(
        values,
        (taken, cancel) => work(taken.Item1, taken.Item2, taken.Item3, taken.Item4, taken.Item5, cancel),
        answer
    )
)
{
    /// <summary>
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3, T4)> values, Func<T0, T1, T2, T3, T4, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, fifth, _) => work(first, second, third, fourth, fifth),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3, T4)> values, Action<T0, T1, T2, T3, T4> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, fifth, _) =>
        {
            work(first, second, third, fourth, fifth);
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
