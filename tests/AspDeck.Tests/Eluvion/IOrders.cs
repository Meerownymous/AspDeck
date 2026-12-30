using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders that an app keeps.
/// </summary>
public interface IOrders
{
    /// <summary>
    /// Saves an order.
    /// </summary>
    Task Save(Order order);

    /// <summary>
    /// Every saved order.
    /// </summary>
    Task<Order[]> All();

    /// <summary>
    /// Order with this id, or that it is missing.
    /// </summary>
    Task<OneOf<Order, NoSuchOrder>> Search(Guid id);

    /// <summary>
    /// Order with its new content, or that it is missing.
    /// </summary>
    Task<OneOf<Order, NoSuchOrder>> Edit(OrderEdit edit);
}
