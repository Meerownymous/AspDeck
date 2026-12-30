using Eluvion.Craft;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order with its new content, or NoSuchOrder if it doesn't exist.
/// </summary>
public sealed class EditedOrder(IOrders orders) : CraftEnvelope<OrderEdit, OneOf<Order, NoSuchOrder>>(orders.Edit);
