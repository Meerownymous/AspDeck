using AspDeck.Feature;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class CronRunTimesTests
{
    [Theory]
    [InlineData("0 3 * * *", "2026-01-10 02:00:00,2026-01-11 02:00:00,2026-01-12 02:00:00")]
    [InlineData("0 3 * * MON", "2026-01-12 02:00:00,2026-01-19 02:00:00,2026-01-26 02:00:00")]
    [InlineData("0 3 * * 7", "2026-01-11 02:00:00,2026-01-18 02:00:00,2026-01-25 02:00:00")]
    [InlineData("0 3 1 * *", "2026-02-01 02:00:00,2026-03-01 02:00:00,2026-04-01 01:00:00")]
    [InlineData("0 3 31 * *", "2026-01-31 02:00:00,2026-03-31 01:00:00,2026-05-31 01:00:00")]
    [InlineData("0 3 29 2 *", "2028-02-29 02:00:00,2032-02-29 02:00:00,2036-02-29 02:00:00")]
    [InlineData("0 3 1 JAN,jul *", "2026-07-01 01:00:00,2027-01-01 02:00:00,2027-07-01 01:00:00")]
    [InlineData("0 3 11 * MON", "2026-01-11 02:00:00,2026-01-12 02:00:00,2026-01-19 02:00:00")]
    [InlineData("0 3 */2 * MON", "2026-01-19 02:00:00,2026-02-09 02:00:00,2026-02-23 02:00:00")]
    [InlineData("  */20\t1-2 *  * * ", "2026-01-10 00:00:00,2026-01-10 00:20:00,2026-01-10 00:40:00")]
    public void ListsTimesOfPattern(string pattern, string moments) =>
        Assert.Equal(
            moments.Split(','),
            new UtcRunTimes(
                new CronRunTimes(
                    pattern,
                    TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")
                ),
                "2026-01-10T00:00:00Z"
            ).Take(3)
        );

    [Theory]
    [InlineData("30 2 * * *", "2026-03-29T00:00:00Z", "2026-03-29 01:30:00,2026-03-30 00:30:00")]
    [InlineData("30 2,3 * * *", "2026-03-29T00:00:00Z", "2026-03-29 01:30:00,2026-03-30 00:30:00")]
    [InlineData("30 * * * *", "2026-03-29T00:00:00Z", "2026-03-29 00:30:00,2026-03-29 01:30:00,2026-03-29 02:30:00")]
    [InlineData("30 2 * * *", "2026-10-24T22:00:00Z", "2026-10-25 00:30:00,2026-10-26 01:30:00")]
    [InlineData("30 2 * * *", "2026-10-25T00:45:00Z", "2026-10-26 01:30:00,2026-10-27 01:30:00")]
    [InlineData("30 * * * *", "2026-10-25T00:00:00Z", "2026-10-25 00:30:00,2026-10-25 01:30:00,2026-10-25 02:30:00")]
    public void FollowsClockChange(string pattern, string start, string moments) =>
        Assert.Equal(
            moments.Split(','),
            new UtcRunTimes(
                new CronRunTimes(
                    pattern,
                    TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")
                ),
                start
            ).Take(moments.Split(',').Length)
        );

    [Theory]
    [InlineData("", "The cron pattern '' has 0 fields. ")]
    [InlineData("@daily", "The cron pattern '@daily' has 1 fields. ")]
    [InlineData("0 0 3 * * *", "The cron pattern '0 0 3 * * *' has 6 fields. ")]
    [InlineData("60 3 * * *", "The minute '60' is not valid")]
    [InlineData("0 24 * * *", "The hour '24' is not valid")]
    [InlineData("0 3 0 * *", "The day of the month '0' is not valid")]
    [InlineData("0 3 * 13 *", "The month '13' is not valid")]
    [InlineData("0 3 * * 8", "The weekday '8' is not valid")]
    [InlineData("0 3 30 2 *", "The cron pattern '0 3 30 2 *' names a day that no month in it has.")]
    [InlineData("0 3 31 4,6 */2", "The cron pattern '0 3 31 4,6 */2' names a day that no month in it has.")]
    public void RefusesInvalidPattern(string pattern, string message) =>
        Assert.StartsWith(
            message,
            Assert.Throws<InvalidOperationException>(() =>
                new UtcRunTimes(
                    new CronRunTimes(pattern, TimeZoneInfo.Utc),
                    "2026-01-10T00:00:00Z"
                ).First()
            ).Message
        );
}
