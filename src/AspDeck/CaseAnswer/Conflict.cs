using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 409 without a body.
/// </summary>
public sealed class Conflict() : CaseAnswerEnvelope(
    new EmptyCaseAnswer(StatusCodes.Status409Conflict)
);
