using AspDeck.CaseAnswer;

namespace AspDeck.Tests.CaseAnswer;

/// <summary>
/// Answer 410 without a body.
/// </summary>
public sealed class Gone() : CaseAnswerEnvelope(new EmptyCaseAnswer(410));
