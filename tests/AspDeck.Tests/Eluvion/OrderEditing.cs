using Eluvion.UseCase;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Gives an order new content.
/// </summary>
public sealed class OrderEditing(IOrders orders) : UseCaseEnvelope<OrderEdit, OneOf<Order, NoSuchOrder>>(edit =>
    edit.Craft(new EditedOrder(orders))
);
