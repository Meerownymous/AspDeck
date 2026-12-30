using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 404 without a body.
/// </summary>
public sealed class NotFound() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status404NotFound)
);
