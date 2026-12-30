namespace AspDeck.Http;

/// <summary>
/// Answer to the only outcome of a method.
/// </summary>
public sealed class RespondingHttpAnswer<TOutcome>(
    IRequestValue<TOutcome> outcome,
    ICaseAnswer answer
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<TOutcome>(
        outcome,
        answer.Result,
        answer.Describe<TOutcome>
    )
);
