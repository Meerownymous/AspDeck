using System.Globalization;
using AspDeck.Setting;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class RangedNonNullTests
{
    [Theory]
    [InlineData("1")]
    [InlineData("10")]
    public void IsNumberInsideOfRange(string number) =>
        Assert.Equal(
            int.Parse(number),
            new GivenSettings(("Limit", number))
                .Value("Limit", 5)
                .Ranged(1, 10)
                .Value()
        );

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    [InlineData("4711")]
    public void NamesSettingInsteadOfNumber(string number) =>
        Assert.Equal(
            "The number new GivenSettings((\"Limit\", number)).Value(\"Limit\", 5) is outside of 1 to 10.",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings(("Limit", number))
                    .Value("Limit", 5)
                    .Ranged(1, 10)
                    .Value()
            ).Message
        );

    [Fact]
    public void RefusesFallbackOutsideOfRange() =>
        Assert.Throws<InvalidOperationException>(() =>
            new GivenSettings()
                .Value("Limit", 20)
                .Ranged(1, 10)
                .Value()
        );

    [Fact]
    public void RefusesNumberWhereItBecomesAnInt() =>
        Assert.Throws<InvalidOperationException>(() =>
        {
            int _ = 11.Ranged(1, 10);
        });

    [Fact]
    public void RefusesWhatIsNoNumber() =>
        Assert.Throws<InvalidOperationException>(() =>
            double.NaN.Ranged(0, 1)
                .Value()
        );

    [Fact]
    public void NamesFractionWithPointInEveryCulture()
    {
        CultureInfo.CurrentCulture = new CultureInfo("") { NumberFormat = { NumberDecimalSeparator = "," } };

        Assert.Equal(
            "The number 0.4m is outside of 0.5 to 1.",
            Assert.Throws<InvalidOperationException>(() =>
                0.4m.Ranged(0.5m, 1)
                    .Value()
            ).Message
        );
    }

    [Fact]
    public void RefusesSwappedRange() =>
        Assert.Equal(
            "The range 10 to 1 of 5 has no number. Put the smaller one first.",
            Assert.Throws<InvalidOperationException>(() =>
                5.Ranged(10, 1)
                    .Value()
            ).Message
        );
}
