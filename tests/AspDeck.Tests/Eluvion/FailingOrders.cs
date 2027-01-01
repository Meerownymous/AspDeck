using OneOf;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Orders that fail with the given message.
/// </summary>
public sealed class FailingOrders(string message) : OrdersEnvelope(
    _ => Task.FromException(new InvalidOperationException(message)),
    () => Task.FromException<Order[]>(new InvalidOperationException(message)),
    _ => Task.FromException<OneOf<Order, NoSuchOrder>>(new InvalidOperationException(message)),
    _ => Task.FromException<OneOf<Order, NoSuchOrder>>(new InvalidOperationException(message))
);
