using System.Runtime.CompilerServices;

namespace AspDeck.Tests.Route;

/// <summary>
/// Orders that take twenty seconds and report when they start and when they are cancelled.
/// </summary>
public sealed class SlowOrders(TaskCompletionSource started, TaskCompletionSource cancelled) : IAsyncEnumerable<Order>
{
    public IAsyncEnumerator<Order> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        Orders()
            .GetAsyncEnumerator(cancellationToken);

    private async IAsyncEnumerable<Order> Orders([EnumeratorCancellation] CancellationToken cancel = default)
    {
        yield return new Order(Guid.NewGuid());
        await using var registration = cancel.Register(() => cancelled.TrySetResult());
        started.TrySetResult();
        await Task.Delay(
            TimeSpan.FromSeconds(20),
            cancel
        );
    }
}
