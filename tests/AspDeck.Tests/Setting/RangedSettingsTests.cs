using System.Globalization;
using AspDeck.Setting;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class RangedSettingsTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("11")]
    public void RefuseNumberOutsideOfRangeInEachForm(string number)
    {
        var settings =
            new GivenSettings(("Limit", number), ("Limits:0", "5"), ("Limits:1", number), ("People:Ada", number))
                .Ranged(1, 10);
        foreach (
            var (name, read) in
            new (string, Action)[]
            {
                ("Limit", () => settings.Value("Limit")),
                ("Limit", () => settings.Value<int>("Limit")),
                ("Limit", () => settings.Value("Limit", 5)),
                ("Limits", () => settings.Values<int>("Limits")),
                ("People:Ada", () => settings.ValueMap<int>("People"))
            }
        )
            Assert.Equal(
                $"The setting \"{name}\" is outside of 1 to 10.",
                Assert.Throws<InvalidOperationException>(read).Message
            );
    }

    [Theory]
    [InlineData("1")]
    [InlineData("10")]
    public void KeepNumberInsideOfRangeInEachForm(string number)
    {
        var settings =
            new GivenSettings(("Limit", number), ("Limits:0", number), ("People:Ada", number))
                .Ranged(1, 10);

        Assert.Equal(
            Enumerable.Repeat(number, 5),
            [
                settings.Value("Limit"),
                $"{settings.Value<int>("Limit")}",
                $"{settings.Value("Limit", 5)}",
                $"{settings.Values<int>("Limits")[0]}",
                $"{settings.ValueMap<int>("People")["ada"]}"
            ]
        );
    }

    [Fact]
    public void KeepFallback() =>
        Assert.Equal(
            20,
            new GivenSettings()
                .Ranged(1, 10)
                .Value("Limit", 20)
        );

    [Fact]
    public void NameFractionWithPointInEveryCulture()
    {
        CultureInfo.CurrentCulture = new CultureInfo("") { NumberFormat = { NumberDecimalSeparator = "," } };

        Assert.Equal(
            "The setting \"Share\" is outside of 0.5 to 1.",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings(("Share", "0.4"))
                    .Ranged(0.5, 1)
                    .Value<double>("Share")
            ).Message
        );
    }

    [Fact]
    public void RefuseTextAsInnerSettingsDo() =>
        Assert.Equal(
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings(("Limit", "ten"))
                    .Value("Limit", 5)
            ).Message,
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings(("Limit", "ten"))
                    .Ranged(1, 10)
                    .Value("Limit", 5)
            ).Message
        );

    [Theory]
    [InlineData("5")]
    [InlineData("")]
    public void RefuseSwappedRange(string number) =>
        Assert.Equal(
            "The range 10 to 1 of the setting \"Limit\" has no number. Put the smaller one first.",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings((number.Length > 0 ? "Limit" : "Other", number))
                    .Ranged(10, 1)
                    .Value("Limit", 5)
            ).Message
        );
}
