using AspDeck.Feature;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class MonthlyRunTimeTests
{
    [Fact]
    public void RunsOnLastDayOfShortMonth() =>
        Assert.Equal(
            ["2026-01-31 03:00:00", "2026-02-28 03:00:00", "2026-03-31 03:00:00", "2026-04-30 03:00:00"],
            new UtcRunTimes(
                new MonthlyRunTime(31, new TimeOnly(3, 0), TimeZoneInfo.Utc),
                "2026-01-10T00:00:00Z"
            ).Take(4)
        );

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void RefusesDayOfNoMonth(int day) =>
        Assert.StartsWith(
            $"A monthly run cannot come on day {day}. ",
            Assert.Throws<InvalidOperationException>(() =>
                new UtcRunTimes(
                    new MonthlyRunTime(day, new TimeOnly(3, 0), TimeZoneInfo.Utc),
                    "2026-01-10T00:00:00Z"
                ).First()
            ).Message
        );
}
