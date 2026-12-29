using AspDeck.Setting;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class NonEmptySettingsTests
{
    [Fact]
    public void RefuseEmptyTextOfEachForm()
    {
        var settings =
            new NonEmptySettings(
                "shop",
                new GivenSettings(("Name", ""), ("Countries:0", "DE"), ("Countries:1", ""), ("Teas:Green", ""))
            );
        foreach (
            var read in
            new Action[]
            {
                () => settings.Value("Name"),
                () => settings.Value<string>("Name"),
                () => settings.Value("Name", "Tea"),
                () => settings.Values<string>("Countries"),
                () => settings.ValueMap<string>("Teas")
            }
        )
            Assert.Contains(
                "of the shop is empty.",
                Assert.Throws<InvalidOperationException>(read).Message
            );
    }

    [Fact]
    public void KeepFilledValues()
    {
        var settings =
            new NonEmptySettings(
                "shop",
                new GivenSettings(("Limit", "3"), ("Limits:Ada", "5"))
            );

        Assert.Equal(
            (3, 7, 5),
            (settings.Value<int>("Limit"), settings.Value("Unknown", 7), settings.ValueMap<int>("Limits")["ada"])
        );
    }
}
