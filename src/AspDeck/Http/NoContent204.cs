using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 204 without a body.
/// </summary>
public sealed class NoContent204() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status204NoContent)
);
