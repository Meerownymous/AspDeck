using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 201 with the value as JSON.
/// </summary>
public sealed class Created201() : CaseAnswerEnvelope(
    new JsonCaseAnswer(StatusCodes.Status201Created)
);
