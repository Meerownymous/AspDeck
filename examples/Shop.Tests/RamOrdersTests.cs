using System.Collections.Concurrent;
using AspDeck;
using Xunit;

namespace Shop.Tests;

public sealed class RamOrdersTests
{
    [Theory]
    [InlineData(7, 1)]
    [InlineData(1, 6)]
    public void KeepsNoMailForRefusedOrder(int productId, int count)
    {
        var mailsByOrder = new ConcurrentDictionary<Guid, WaitingMail>();
        new RamOrders(
            new RamShelf(
                new ShelfSize(5),
                new Product(1, "Green tea", 4.50m, 5)
            ),
            mailsByOrder,
            TimeProvider.System
        ).Add(
            new User(Guid.Empty, "ada", ""),
            new NewOrder(productId, count)
        );

        Assert.Empty(mailsByOrder);
    }

    [Fact]
    public void AddsUpPrice()
    {
        var ada = new User(Guid.Empty, "ada", "");
        var orders =
            new RamOrders(
                new RamShelf(
                    new ShelfSize(5),
                    new Product(1, "Green tea", 4.50m, 5)
                ),
                [],
                TimeProvider.System
            );
        orders.Add(ada, new NewOrder(1, 2));

        Assert.Equal(
            9.00m,
            orders.Of(ada)[0].Total
        );
    }
}
