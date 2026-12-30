namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method with three request values has finished.
/// </summary>
public sealed class OutcomelessHttpAnswer<T0, T1, T2>(
    IRequestValue<(T0, T1, T2)> values,
    Func<T0, T1, T2, CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomelessHttpAnswer<(T0, T1, T2)>(
        values,
        (taken, cancel) => work(taken.Item1, taken.Item2, taken.Item3, cancel),
        answer
    )
)
{
    /// <summary>
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2)> values, Func<T0, T1, T2, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, _) => work(first, second, third),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2)> values, Action<T0, T1, T2> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, _) =>
        {
            work(first, second, third);
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
