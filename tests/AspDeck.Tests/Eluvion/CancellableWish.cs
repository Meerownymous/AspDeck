using Eluvion.Craft;
using Eluvion.UseCase;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Tells whether its run can be cancelled.
/// </summary>
public sealed class CancellableWish() : UseCaseEnvelope<int, bool>(wish =>
    wish.Craft(
        new AsCraft<int, bool>((_, cancel) => Task.FromResult(cancel.CanBeCanceled))
    )
);
