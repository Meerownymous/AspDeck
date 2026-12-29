using Eluvion.UseCase;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class OrderingTests
{
    [Fact]
    public async Task RefusesCountWithoutServer() =>
        Assert.Equal(
            new RefusedCount(0),
            await new Ordering(new RamOrders())
                .Yield(new NewOrder("Green tea", 0))
        );
}
