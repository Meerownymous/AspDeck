using Eluvion.Craft;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order with this id, or NoSuchOrder if it doesn't exist.
/// </summary>
public sealed class FoundOrder(IOrders orders) : CraftEnvelope<Guid, OneOf<Order, NoSuchOrder>>(orders.Search);
