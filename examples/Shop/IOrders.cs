using AspDeck;
using OneOf;

namespace Shop;

/// <summary>
/// Orders of all users.
/// </summary>
public interface IOrders
{
    /// <summary>
    /// Saves an order with a mail about it, or says why not.
    /// </summary>
    OneOf<Order, NoSuchProduct, RefusedCount> Add(User user, NewOrder wish);

    /// <summary>
    /// Orders of a user, the oldest first.
    /// </summary>
    Order[] Of(User user);

    /// <summary>
    /// Order of a user with this id, or that it is missing.
    /// </summary>
    OneOf<Order, NoSuchOrder> Search(User user, Guid id);
}
