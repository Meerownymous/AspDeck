namespace AspDeck.Http;

/// <summary>
/// Answer that says what is missing in place of a function.
/// </summary>
public sealed class MissingHttpAnswer(string advice) : HttpAnswerEnvelope(
    () => throw new InvalidOperationException(advice),
    _ => { }
);
