using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 204 without a body.
/// </summary>
public sealed class NoContent() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status204NoContent)
);
