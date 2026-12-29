using Eluvion.Craft;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Wish for less than one piece, refused.
/// </summary>
public sealed class CountBelowOne() : CaseEnvelope<NewOrder, OneOf<Order, RefusedCount>>(
    wish => wish.Count < 1,
    wish => new RefusedCount(wish.Count)
);
