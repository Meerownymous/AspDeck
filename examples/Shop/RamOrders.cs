using System.Collections.Concurrent;
using AspDeck;
using OneOf;

namespace Shop;

/// <summary>
/// Orders in memory, with products from a shelf.
/// </summary>
public sealed class RamOrders(
    IShelf shelf,
    ConcurrentDictionary<Guid, WaitingMail> mailsByOrder,
    TimeProvider clock
) : IOrders
{
    private readonly ConcurrentQueue<Order> orders = new();

    public OneOf<Order, NoSuchProduct, RefusedCount> Add(User user, NewOrder wish) =>
        shelf
            .Take(wish.ProductId, wish.Count)
            .Match<OneOf<Order, NoSuchProduct, RefusedCount>>(
                product => SaveWithMail(user, product, wish.Count),
                missing => missing,
                refused => refused
            );

    public Order[] Of(User user) =>
        orders
            .Where(order => order.UserId == user.Id)
            .ToArray();

    public OneOf<Order, NoSuchOrder> Search(User user, Guid id) =>
        Of(user)
            .Where(order => order.Id == id)
            .Select<Order, OneOf<Order, NoSuchOrder>>(order => order)
            .FirstOrDefault(new NoSuchOrder(id));

    private Order SaveWithMail(User user, Product product, int count)
    {
        var order = new Order(Guid.NewGuid(), user.Id, product.Name, count, count * product.Price);
        orders.Enqueue(order);
        mailsByOrder[order.Id] =
            new WaitingMail(
                new Mail(order.Id, user.Name, $"Thank you for {count} x {product.Name}."),
                0,
                clock.GetUtcNow()
            );
        return order;
    }
}
