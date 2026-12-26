using System.Globalization;
using AspDeck.Setting;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class GivenSettingsTests
{
    [Fact]
    public void ReadsText() =>
        Assert.Equal(
            "abc",
            new GivenSettings(("Secret", "abc"))
                .Value("Secret")
        );

    [Fact]
    public void ReadsNumber() =>
        Assert.Equal(
            3,
            new GivenSettings(("Limit", "3"))
                .Value<int>("Limit")
        );

    [Fact]
    public void ReadsTimeSpan() =>
        Assert.Equal(
            TimeSpan.FromMinutes(10),
            new GivenSettings(("Pause", "00:10:00"))
                .Value<TimeSpan>("Pause")
        );

    [Fact]
    public void ReadsCapitalizedBool() =>
        Assert.True(
            new GivenSettings(("Open", "True"))
                .Value<bool>("Open")
        );

    [Fact]
    public void ReadsDateAlikeInGermanCulture()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");

        Assert.Equal(
            new DateOnly(2026, 12, 26),
            new GivenSettings(("Day", "12/26/2026"))
                .Value<DateOnly>("Day")
        );
    }

    [Fact]
    public void ReadsDecimalPointInGermanCulture()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");

        Assert.Equal(
            1.5m,
            new GivenSettings(("Rate", "1.5"))
                .Value<decimal>("Rate")
        );
    }

    [Fact]
    public void RefusesDecimalComma() =>
        Assert.Throws<InvalidOperationException>(() =>
            new GivenSettings(("Rate", "1,5"))
                .Value<decimal>("Rate")
        );

    [Fact]
    public void NamesMissingSetting() =>
        Assert.Equal(
            "The setting \"Secret\" is missing in the given settings.",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings()
                    .Value("Secret")
            ).Message
        );

    [Fact]
    public void KeepsUnreadableValueOutOfException() =>
        Assert.Equal(
            "The setting \"Limit\" in the given settings cannot be read as Int32.",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings(("Limit", "ten"))
                    .Value<int>("Limit")
            ).Message
        );

    [Fact]
    public void FallsBackForMissingSetting() =>
        Assert.Equal(
            10,
            new GivenSettings()
                .Value("Limit", 10)
        );

    [Fact]
    public void PrefersValueToFallback() =>
        Assert.Equal(
            3,
            new GivenSettings(("Limit", "3"))
                .Value("Limit", 10)
        );

    [Fact]
    public void RefusesUnreadableValueDespiteFallback() =>
        Assert.Throws<InvalidOperationException>(() =>
            new GivenSettings(("Limit", "ten"))
                .Value("Limit", 10)
        );
}
