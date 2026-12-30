namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes five values of a request is done.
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
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3, T4)> values, Func<T0, T1, T2, T3, T4, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, fifth, _) => work(first, second, third, fourth, fifth),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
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
