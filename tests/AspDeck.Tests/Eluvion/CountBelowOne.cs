using Eluvion.Craft;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Refusal of a wish for less than one piece.
/// </summary>
public sealed class CountBelowOne() : CaseEnvelope<NewOrder, OneOf<Order, RefusedCount>>(
    wish => wish.Count < 1,
    wish => new RefusedCount(wish.Count)
);
