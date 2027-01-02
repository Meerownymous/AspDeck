using AspDeck.Scalar;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case with a new wish each time.
/// </summary>
// It also makes one wish before the first run, without running the use case.
public sealed class TakingWork<TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    Func<TWish> wish
) : ScalarEnvelope<Func<CancellationToken, Task<TOutcome>>>(() =>
{
    _ = wish();
    return cancel => useCase.Yield(wish(), cancel);
});

/// <summary>
/// Smarts that give a use case a new wish each time.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Work that runs the use case with a new wish from the function each time.
    /// </summary>
    public static TakingWork<TWish, TOutcome> Taking<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        Func<TWish> wish
    ) =>
        new TakingWork<TWish, TOutcome>(useCase, wish);
}
