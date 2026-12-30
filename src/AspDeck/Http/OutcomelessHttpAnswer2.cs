namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes two values of a request is done.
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
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1)> values, Func<T0, T1, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, _) => work(first, second),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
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
