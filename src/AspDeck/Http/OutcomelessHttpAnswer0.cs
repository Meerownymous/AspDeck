namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method without request values has finished.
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
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(Func<Task> work, ICaseAnswer answer) : this(
        _ => work(),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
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
