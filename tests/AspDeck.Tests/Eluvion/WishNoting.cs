using Eluvion.Craft;
using Eluvion.Effect;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Notes its wish and gives it back.
/// </summary>
public sealed class WishNoting<T>(ICollection<T> notes) : UseCaseEnvelope<T, OneOf<T, None>>(wish =>
    wish
        .Effect(new AsEffect<T>(notes.Add))
        .Craft(new AsCraft<T, OneOf<T, None>>(value => value))
);
