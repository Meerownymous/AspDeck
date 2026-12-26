using AspDeck.Setting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class ConfigurationSettingsTests
{
    [Fact]
    public void ReadsValueOfNestedObject()
    {
        using var json = new MemoryStream("""{ "Login": { "Secret": "abc" } }"""u8.ToArray());

        Assert.Equal(
            "abc",
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
            ).Value("Login:Secret")
        );
    }

    [Fact]
    public void RefusesNameOfObject()
    {
        using var json = new MemoryStream("""{ "Login": { "Secret": "abc" } }"""u8.ToArray());
        var settings =
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
            );

        Assert.Equal(
            "The setting \"Login\" is missing in the configuration.",
            Assert.Throws<InvalidOperationException>(() => settings.Value("Login")).Message
        );
    }
}
