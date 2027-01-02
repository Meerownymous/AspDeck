using Eluvion.Craft;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Done, or Unavailable in place of a failure.
/// </summary>
public sealed class AnswerAsHealth()
    : CraftEnvelope<OneOf<Done, Exception>, OneOf<Done, Unavailable>>(answer =>
        answer.MapT1(_ => new Unavailable("The database does not answer."))
    );
