using System.Collections.Concurrent;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders in memory.
/// </summary>
public sealed class RamOrders : IOrders
{
    private readonly ConcurrentQueue<Order> orders = new();

    public Task Save(Order order)
    {
        orders.Enqueue(order);
        return Task.CompletedTask;
    }

    public Task<Order[]> All() => Task.FromResult(orders.ToArray());
}
