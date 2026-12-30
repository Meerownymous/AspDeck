namespace AspDeck.Http;

/// <summary>
/// Answer that throws with the given advice when its route is mapped.
/// </summary>
public sealed class MissingHttpAnswer(string advice) : HttpAnswerEnvelope(
    () => throw new InvalidOperationException(advice),
    _ => { }
);
