using AspDeck.Setting;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class SectionSettingsTests
{
    [Fact]
    public void ReadsTextBelowSection() =>
        Assert.Equal(
            "abc",
            new GivenSettings(("Login:Secret", "abc"))
                .Section("Login")
                .Value("Secret")
        );

    [Fact]
    public void ReadsNumberBelowSection() =>
        Assert.Equal(
            3,
            new GivenSettings(("Orders:Limit", "3"))
                .Section("Orders")
                .Value<int>("Limit")
        );

    [Fact]
    public void ReadsListBelowSection() =>
        Assert.Equal(
            ["DE", "AT"],
            new GivenSettings(("Orders:Countries:0", "DE"), ("Orders:Countries:1", "AT"))
                .Section("Orders")
                .Values<string>("Countries")
        );

    [Fact]
    public void ReadsMapBelowSectionInAnyCase() =>
        Assert.Equal(
            10,
            new GivenSettings(("Orders:Limits:Bob", "10"))
                .Section("Orders")
                .ValueMap<int>("Limits")["bob"]
        );

    [Fact]
    public void FallsBackBelowSection() =>
        Assert.Equal(
            10,
            new GivenSettings(("Limit", "3"))
                .Section("Orders")
                .Value("Limit", 10)
        );

    [Fact]
    public void NamesMissingSettingInFull() =>
        Assert.Contains(
            "\"Shop:Login:Secret\"",
            Assert.Throws<InvalidOperationException>(() =>
                new GivenSettings()
                    .Section("Shop")
                    .Section("Login")
                    .Value("Secret")
            ).Message
        );
}
