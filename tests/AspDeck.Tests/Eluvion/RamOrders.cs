using System.Collections.Concurrent;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders in the given memory.
/// </summary>
public sealed class RamOrders(ConcurrentDictionary<Guid, Order> ordersById) : OrdersEnvelope(
    order =>
    {
        ordersById[order.Id] = order;
        return Task.CompletedTask;
    },
    () => Task.FromResult(ordersById.Values.ToArray()),
    id =>
        Task.FromResult<OneOf<Order, NoSuchOrder>>(
            ordersById.TryGetValue(id, out var order) ? order : new NoSuchOrder(id)
        ),
    edit =>
        Task.FromResult<OneOf<Order, NoSuchOrder>>(
            ordersById.ContainsKey(edit.Id)
                ? ordersById[edit.Id] = new Order(edit.Id, edit.Content.Item, edit.Content.Count)
                : new NoSuchOrder(edit.Id)
        )
)
{
    /// <summary>
    /// Orders in memory, beginning with the given ones.
    /// </summary>
    public RamOrders(params Order[] orders) : this(
        new ConcurrentDictionary<Guid, Order>(orders.ToDictionary(order => order.Id))
    )
    { }
}
