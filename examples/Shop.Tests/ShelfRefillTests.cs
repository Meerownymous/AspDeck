using System.Threading.Channels;
using AspDeck.Testing;
using Xunit;

namespace Shop.Tests;

public sealed class ShelfRefillTests
{
    [Fact]
    public async Task FillsShelfAsAppStarts()
    {
        var filled = new TaskCompletionSource();
        var shelf =
            new RamShelf(
                new ShelfSize(5),
                new Product(1, "Green tea", 4.50m, 0)
            );
        using var app =
            new ShopApp(
                new RefillNotingShelf(() => filled.TrySetResult(), shelf),
                TimeProvider.System
            );
        await app.StartAsync();
        await filled.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            [new Product(1, "Green tea", 4.50m, 5)],
            await shelf.Products()
                .ToArrayAsync()
        );
    }

    [Fact]
    public async Task RunsEachMinute()
    {
        var times = Channel.CreateUnbounded<DateTimeOffset>();
        var clock =
            new WaitFilteringClock(
                TimeSpan.FromMinutes(1),
                new JumpingClock(DateTimeOffset.UnixEpoch)
            );
        using var app =
            new ShopApp(
                new RefillNotingShelf(
                    () => times.Writer.TryWrite(clock.GetUtcNow()),
                    new RamShelf(new ShelfSize(5))
                ),
                clock
            );
        await app.StartAsync();

        Assert.Equal(
            [
                DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch.AddMinutes(1),
                DateTimeOffset.UnixEpoch.AddMinutes(2)
            ],
            await times.Reader.ReadAllAsync()
                .Take(3)
                .ToArrayAsync()
                .AsTask()
                .WaitAsync(TimeSpan.FromSeconds(10))
        );
    }
}
