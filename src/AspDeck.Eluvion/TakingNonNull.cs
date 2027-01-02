using AspDeck.Null;
using Eluvion;
using Eluvion.UseCase;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case with the same wish each time.
/// </summary>
// The function makes the wish as soon as somebody asks for the work, which a Cycle does when the app starts.
public sealed class TakingNonNull<TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    Func<TWish> wish
) : NonNullEnvelope<Func<CancellationToken, Task<TOutcome>>>(() =>
{
    var made = wish();
    return cancel => useCase.Yield(made, cancel);
});

/// <summary>
/// Smarts that give a use case the same wish each time.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// Work that runs the use case with the wish that the function makes when the app starts.
    /// </summary>
    public static TakingNonNull<TWish, TOutcome> Taking<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase,
        Func<TWish> wish
    ) =>
        new TakingNonNull<TWish, TOutcome>(useCase, wish);
}
