using AspDeck.Null;
using Eluvion;
using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Work that runs a use case with the same wish each time.
/// </summary>
// The function makes the wish as soon as somebody asks for the work, which a Cycle does when the app starts. If the use case
// refuses the wish, the run fails, and its exception shows the refusal.
public sealed class TakingNonNull<TWish, TOutcome>(
    IUseCase<TWish, TOutcome> useCase,
    Func<TWish> wish
) : NonNullEnvelope<Func<CancellationToken, Task>>(() =>
{
    var made = wish();
    return
        async cancel =>
            ThrowIfRefused(
                await useCase.Yield(made, cancel)
            );
})
{
    private static void ThrowIfRefused(TOutcome outcome)
    {
        foreach (
            var refusal in
            Enumerable
                .Repeat(outcome, 1)
                .OfType<IOneOf>()
                .Select(union => union.Value)
                .Concat(
                    Enumerable
                        .Repeat(outcome, 1)
                        .OfType<object>()
                ).OfType<IRefusal>()
        )
            throw new InvalidOperationException($"The use case refused: {refusal}");
    }
}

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
