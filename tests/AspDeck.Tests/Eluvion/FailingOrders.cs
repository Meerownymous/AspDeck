using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders that fail with the given message.
/// </summary>
public sealed class FailingOrders(string message) : IOrders
{
    public Task Save(Order order) => Task.FromException(new InvalidOperationException(message));

    public Task<Order[]> All() => Task.FromException<Order[]>(new InvalidOperationException(message));

    public Task<OneOf<Order, NoSuchOrder>> Search(Guid id) =>
        Task.FromException<OneOf<Order, NoSuchOrder>>(new InvalidOperationException(message));

    public Task<OneOf<Order, NoSuchOrder>> Edit(OrderEdit edit) =>
        Task.FromException<OneOf<Order, NoSuchOrder>>(new InvalidOperationException(message));
}
