using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 422 with the value as JSON.
/// </summary>
public sealed class Unprocessable422() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status422UnprocessableEntity)
);
