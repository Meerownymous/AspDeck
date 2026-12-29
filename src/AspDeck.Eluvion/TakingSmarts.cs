using Eluvion;

namespace AspDeck.Eluvion;

/// <summary>
/// Smart that takes the wish of a use case from a request.
/// </summary>
public static class TakingSmarts
{
    /// <summary>
    /// Use case that takes its wish from the value of a request.
    /// </summary>
    public static TakingUseCase<TWish, TOutcome> Taking<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        IRequestValue<TWish> wish
    ) =>
        new TakingUseCase<TWish, TOutcome>(useCase, wish);
}
