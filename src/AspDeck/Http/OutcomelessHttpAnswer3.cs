namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes three values of a request is done.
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
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<(T0, T1, T2)> values, Func<T0, T1, T2, Task> work, ICaseAnswer answer) : this(
        values,
        (first, second, third, _) => work(first, second, third),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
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
