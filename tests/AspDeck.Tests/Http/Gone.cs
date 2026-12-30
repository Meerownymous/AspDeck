using AspDeck.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Answer 410 without a body.
/// </summary>
public sealed class Gone() : CaseAnswerEnvelope(new EmptyCaseAnswer(410));
