namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes four values of a request is done.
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
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2, T3)> values, Func<T0, T1, T2, T3, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, fourth, _) => work(first, second, third, fourth),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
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
