using Eluvion.Craft;
using Eluvion.UseCase;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Gives the outcome at the requested position.
/// </summary>
public sealed class OutcomeAtPosition<T>(params T[] outcomes) : UseCaseEnvelope<int, T>(position =>
    position.Craft(new AsCraft<int, T>(index => outcomes[index]))
);
