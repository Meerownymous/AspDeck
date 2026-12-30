using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 200 with the value as JSON.
/// </summary>
public sealed class Ok200() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status200OK)
);
