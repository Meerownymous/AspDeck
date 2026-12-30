using AspDeck;
using OneOf;

namespace Shop.Tests;

/// <summary>
/// Orders that always fail, with the given message.
/// </summary>
public sealed class FailingOrders(string message) : IOrders
{
    public OneOf<Order, NoSuchProduct, RefusedCount> Add(User user, NewOrder wish) =>
        throw new InvalidOperationException(message);

    public Order[] Of(User user) => throw new InvalidOperationException(message);

    public OneOf<Order, NoSuchOrder> Search(User user, Guid id) =>
        throw new InvalidOperationException(message);
}
