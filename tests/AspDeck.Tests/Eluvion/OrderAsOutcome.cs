using Eluvion.Craft;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order as the outcome of its wish.
/// </summary>
public sealed class OrderAsOutcome() : CraftEnvelope<Order, OneOf<Order, RefusedCount>>(order => order);
