using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer 503 without a body.
/// </summary>
public sealed class Unavailable503() : CaseAnswerEnvelope(new EmptyCaseAnswer(StatusCodes.Status503ServiceUnavailable));
