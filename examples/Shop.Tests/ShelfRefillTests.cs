using System.Threading.Channels;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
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
            new TestedApp(
                new ShelfRefill(
                    () =>
                    {
                        shelf.Refill();
                        filled.TrySetResult();
                    },
                    TimeProvider.System
                )
            );
        await app.StartAsync();
        await filled.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        using var app =
            new TestedApp(
                new ShelfRefill(
                    () => times.Writer.TryWrite(clock.GetUtcNow()),
                    clock
                )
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
                .WaitAsync(
                    TimeSpan.FromSeconds(10)
                )
        );
    }
}
