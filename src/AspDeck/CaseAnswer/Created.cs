using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer 201 with the value as JSON.
/// </summary>
public sealed class Created() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status201Created)
);
