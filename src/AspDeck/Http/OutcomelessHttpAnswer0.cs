namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes no value of a request is done.
/// </summary>
public sealed class OutcomelessHttpAnswer(
    Func<CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomelessHttpAnswer<ValueTuple>(
        new EmptyRequestValue(),
        (_, cancel) => work(cancel),
        answer
    )
)
{
    /// <summary>
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(Func<Task> work, ICaseAnswer answer) : this(
        _ => work(),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
    /// </summary>
    public OutcomelessHttpAnswer(Action work, ICaseAnswer answer) : this(
        _ =>
        {
            work();
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
