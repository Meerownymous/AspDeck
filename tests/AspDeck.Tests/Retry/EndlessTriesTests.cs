using AspDeck.Retry;
using Xunit;

namespace AspDeck.Tests.Retry;

public sealed class EndlessTriesTests
{
    [Fact]
    public void RepeatLastPause() =>
        Assert.Equal(
            [1, 5, 5, 5],
            new EndlessTries(
                [
                    TimeSpan.FromMinutes(1),
                    TimeSpan.FromMinutes(5)
                ]
            ).Take(4)
                .Select(pause => pause.TotalMinutes)
        );

    [Fact]
    public void GrowToFourHours() =>
        Assert.Equal(
            [1, 2, 4, 8, 16, 32, 64, 128, 256, 256, 256],
            new EndlessTries()
                .Take(11)
                .Select(pause => pause.TotalMinutes)
        );

    [Fact]
    public void TakeEndlessPauses() =>
        Assert.Equal(
            TimeSpan.FromMinutes(5),
            new EndlessTries(
                new EndlessTries(
                    [
                        TimeSpan.FromMinutes(5)
                    ]
                )
            ).ElementAt(1000)
        );

    [Fact]
    public void EndWithoutPause() =>
        Assert.Empty(
            new EndlessTries(new SingleTry())
        );
}
