using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 200 with the value as JSON.
/// </summary>
public sealed class Ok() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status200OK)
);
