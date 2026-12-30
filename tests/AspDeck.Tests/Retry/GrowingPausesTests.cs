using AspDeck.Retry;
using Xunit;

namespace AspDeck.Tests.Retry;

public sealed class GrowingPausesTests
{
    [Fact]
    public void DoubleFromOneMinuteUpToOneDay() =>
        Assert.Equal(
            [1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 1440, 1440],
            new GrowingPauses()
                .Select(pause => pause.TotalMinutes)
        );

    [Fact]
    public void LastOverWeekend() =>
        Assert.Equal(
            new TimeSpan(3, 10, 7, 0),
            new GrowingPauses()
                .Aggregate((sum, pause) => sum + pause)
        );

    [Fact]
    public void DoubleGivenPause() =>
        Assert.Equal(
            [5, 10, 20],
            new GrowingPauses(
                TimeSpan.FromSeconds(5),
                4
            ).Select(pause => pause.TotalSeconds)
        );

    [Fact]
    public void StayAtOneDay() =>
        Assert.Equal(
            [10, 20, 24, 24],
            new GrowingPauses(
                TimeSpan.FromHours(10),
                5
            ).Select(pause => pause.TotalHours)
        );

    [Fact]
    public void KeepGivenPauseAboveOneDay() =>
        Assert.Equal(
            [7, 7],
            new GrowingPauses(
                TimeSpan.FromDays(7),
                3
            ).Select(pause => pause.TotalDays)
        );

    [Fact]
    public void GrowThroughThousandsOfTries() =>
        Assert.Equal(
            TimeSpan.FromDays(1),
            new GrowingPauses(
                TimeSpan.FromMinutes(1),
                5000
            ).Last()
        );

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    public void AreNoneWithoutSecondTry(int tries) =>
        Assert.Empty(
            new GrowingPauses(
                TimeSpan.FromMinutes(1),
                tries
            )
        );
}
