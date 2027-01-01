using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders that the given functions save, find and edit.
/// </summary>
public abstract class OrdersEnvelope(
    Func<Order, Task> save,
    Func<Task<Order[]>> all,
    Func<Guid, Task<OneOf<Order, NoSuchOrder>>> idAsOrder,
    Func<OrderEdit, Task<OneOf<Order, NoSuchOrder>>> editAsOrder
) : IOrders
{
    public Task Save(Order order) => save(order);

    public Task<Order[]> All() => all();

    public Task<OneOf<Order, NoSuchOrder>> Search(Guid id) => idAsOrder(id);

    public Task<OneOf<Order, NoSuchOrder>> Edit(OrderEdit edit) => editAsOrder(edit);
}
