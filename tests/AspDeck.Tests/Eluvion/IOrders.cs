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
}
