namespace AspDeck.Http;

/// <summary>
/// Answer sent after a method with one request value has finished.
/// </summary>
public sealed class OutcomelessHttpAnswer<T>(
    IRequestValue<T> value,
    Func<T, CancellationToken, Task> work,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new RespondingHttpAnswer<ValueTuple>(
        new MethodRequestValue<T, ValueTuple>(
            value,
            async (taken, cancel) =>
            {
                await work(taken, cancel);
                return ValueTuple.Create();
            }
        ),
        new BodyRefusingCaseAnswer(answer)
    )
)
{
    /// <summary>
    /// Answer sent after a method that can't be cancelled has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<T> value, Func<T, Task> work, ICaseAnswer answer) : this(
        value,
        (taken, _) => work(taken),
        answer
    )
    { }

    /// <summary>
    /// Answer sent after a synchronous method has finished.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<T> value, Action<T> work, ICaseAnswer answer) : this(
        value,
        taken =>
        {
            work(taken);
            return Task.CompletedTask;
        },
        answer
    )
    { }
}
