using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 404 without a body.
/// </summary>
public sealed class NotFound404() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status404NotFound)
);
