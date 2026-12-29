namespace AspDeck.Http;

/// <summary>
/// Answer to an outcome with a single case.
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
