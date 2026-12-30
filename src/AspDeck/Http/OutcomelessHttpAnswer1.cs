using AspDeck.CaseAnswer;

namespace AspDeck.Http;

/// <summary>
/// Answer once a method that takes a value of a request is done.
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
    /// Answer once a method that no one can cancel is done.
    /// </summary>
    public OutcomelessHttpAnswer(IRequestValue<T> value, Func<T, Task> work, ICaseAnswer answer) : this(
        value,
        (taken, _) => work(taken),
        answer
    )
    { }

    /// <summary>
    /// Answer once a method that works at once is done.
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
