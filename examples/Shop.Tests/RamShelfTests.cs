using Xunit;

namespace Shop.Tests;

public sealed class RamShelfTests
{
    [Fact]
    public async Task ReadsProductsAnewEachTime()
    {
        var shelf =
            new RamShelf(
                new ShelfSize(5),
                new Product(1, "Green tea", 4.50m, 5)
            );
        var products = shelf.Products();
        shelf.Take(1, 2);

        Assert.Equal(
            [new Product(1, "Green tea", 4.50m, 3)],
            await products.ToArrayAsync()
        );
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(1, 2)]
    public async Task RefillsToNewSizeAtLeast(int stock, int refilled)
    {
        var shelf =
            new RamShelf(
                new ShelfSize(9),
                new Product(1, "Green tea", 4.50m, stock)
            );
        shelf.Resize(new ShelfSize(2));
        await shelf.Refill();

        Assert.Equal(
            [new Product(1, "Green tea", 4.50m, refilled)],
            await shelf.Products()
                .ToArrayAsync()
        );
    }

    [Fact]
    public async Task SellsNoPieceTwice()
    {
        const int ROUNDS = 20;
        const int RACERS = 16;
        const int TRIES = 100;
        const int PIECES = 800;
        var sold = 0;
        for (var round = 0; round < ROUNDS; round++)
        {
            var shelf =
                new RamShelf(
                    new ShelfSize(PIECES),
                    new Product(1, "Green tea", 4.50m, PIECES)
                );
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var racers =
                Enumerable.Range(0, RACERS)
                    .Select(async _ =>
                    {
                        await gate.Task;
                        return Enumerable.Range(0, TRIES)
                            .Sum(_ =>
                                shelf
                                    .Take(1, 1)
                                    .Match(_ => 1, _ => 0, _ => 0)
                            );
                    }).ToArray();
            gate.SetResult();
            var soldByRacer = await Task.WhenAll(racers);
            sold += soldByRacer.Sum();
        }

        Assert.Equal(ROUNDS * PIECES, sold);
    }
}
