using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 409 without a body.
/// </summary>
public sealed class Conflict409() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status409Conflict)
);
