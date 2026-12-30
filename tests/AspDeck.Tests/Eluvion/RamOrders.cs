using System.Collections.Concurrent;
using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders in memory.
/// </summary>
public sealed class RamOrders(params Order[] orders) : IOrders
{
    private readonly ConcurrentDictionary<Guid, Order> ordersById =
        new(
            orders.ToDictionary(order => order.Id)
        );

    public Task Save(Order order)
    {
        ordersById[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order[]> All() => Task.FromResult(ordersById.Values.ToArray());

    public Task<OneOf<Order, NoSuchOrder>> Search(Guid id) =>
        Task.FromResult<OneOf<Order, NoSuchOrder>>(
            ordersById.TryGetValue(id, out var order) ? order : new NoSuchOrder(id)
        );

    public Task<OneOf<Order, NoSuchOrder>> Edit(OrderEdit edit) =>
        Task.FromResult<OneOf<Order, NoSuchOrder>>(
            ordersById.ContainsKey(edit.Id)
                ? ordersById[edit.Id] = new Order(edit.Id, edit.Content.Item, edit.Content.Count)
                : new NoSuchOrder(edit.Id)
        );
}
