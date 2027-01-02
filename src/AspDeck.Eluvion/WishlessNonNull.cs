using AspDeck.Ingredient;
using AspDeck.Null;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case without a wish.
/// </summary>
public sealed class WishlessNonNull<TOutcome>(IUseCase<ValueTuple, TOutcome> useCase)
    : NonNullEnvelope<Func<CancellationToken, Task<TOutcome>>>(() =>
        cancel => useCase.Yield(new ValueTuple(), cancel)
    );

/// <summary>
/// Smarts that give a cycle a use case.
/// </summary>
public static partial class DoingSmarts
{
    /// <summary>
    /// Cycle that runs the use case without a wish.
    /// </summary>
    public static Cycle Doing<TOutcome>(this Cycle cycle, IUseCase<ValueTuple, TOutcome> useCase) =>
        new Cycle(
            cycle,
            new WorkNonNull<TOutcome>(new WishlessNonNull<TOutcome>(useCase))
        );
}
