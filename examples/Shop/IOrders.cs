using AspDeck;
using OneOf;

namespace Shop;

/// <summary>
/// Orders of all users.
/// </summary>
public interface IOrders
{
    /// <summary>
    /// Saves an order and an email about it, or says why it can't.
    /// </summary>
    OneOf<Order, NoSuchProduct, RefusedCount> Add(User user, NewOrder wish);

    /// <summary>
    /// Orders of a user, the oldest first.
    /// </summary>
    Order[] Of(User user);

    /// <summary>
    /// Order of a user with this id, or NoSuchOrder if there is none.
    /// </summary>
    OneOf<Order, NoSuchOrder> Search(User user, Guid id);
}
