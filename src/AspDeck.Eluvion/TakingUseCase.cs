using AspDeck.Http;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Outcome of a use case that takes its wish from a request.
/// </summary>
public sealed class TakingUseCase<TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    IRequestValue<TWish> wish
) : RequestValueEnvelope<TOutcome>(
    new MethodRequestValue<TWish, TOutcome>(wish, useCase.Yield)
);
