using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 422 with the value as JSON.
/// </summary>
public sealed class Unprocessable() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status422UnprocessableEntity)
);
