using AspDeck.Cron;
using Xunit;

namespace AspDeck.Tests.Cron;

public sealed class CronFieldNumbersTests
{
    [Theory]
    [InlineData("*", "0,1,2,3,4,5,6,7")]
    [InlineData("3", "3")]
    [InlineData("1-3", "1,2,3")]
    [InlineData("5,1,1-2", "1,2,5")]
    [InlineData("*/3", "0,3,6")]
    [InlineData("1-6/2", "1,3,5")]
    [InlineData("MON", "1")]
    [InlineData("mon-Wed,sun", "0,1,2,3")]
    [InlineData("SAT-SUN", "6,7")]
    [InlineData("SUN-MON", "0,1")]
    public void ListsNumbers(string text, string numbers) =>
        Assert.Equal(
            numbers,
            string.Join(
                ",",
                new CronFieldNumbers("weekday", text, (0, 7), "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN")
            )
        );

    [Theory]
    [InlineData("")]
    [InlineData("8")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("1.5")]
    [InlineData("3-1")]
    [InlineData("1-2-3")]
    [InlineData("1,")]
    [InlineData("*/0")]
    [InlineData("*/8")]
    [InlineData("*/")]
    [InlineData("*/2/2")]
    [InlineData("1/2")]
    [InlineData("FEB")]
    [InlineData("**")]
    [InlineData("L")]
    [InlineData("٣")]
    public void RefusesInvalidText(string text) =>
        Assert.StartsWith(
            $"The weekday '{text}' is not valid in a cron pattern. It needs numbers from 0 to 7, ",
            Assert.Throws<InvalidOperationException>(() =>
                new CronFieldNumbers("weekday", text, (0, 7), "SUN", "MON")
                    .Count()
            ).Message
        );
}
