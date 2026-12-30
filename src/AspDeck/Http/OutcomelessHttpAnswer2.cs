namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method with two request values has finished.
/// </summary>
public sealed class OutcomelessHttpAnswer<T0, T1>(
    IRequestValue<(T0, T1)> values,
    Func<T0, T1, CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomelessHttpAnswer<(T0, T1)>(
        values,
        (taken, cancel) => work(taken.Item1, taken.Item2, cancel),
        answer
    )
)
{
    /// <summary>
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1)> values, Func<T0, T1, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, _) => work(first, second),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1)> values, Action<T0, T1> work, ICaseAnswer answer) : this(
        values,
        (first, second, _) =>
        {
            work(first, second);
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
