using System.Text;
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

    [Theory]
    [InlineData("""{ "Limits": [3, 5] }""", new[] { 3, 5 })]
    [InlineData("""{ "Limits": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10] }""", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
    [InlineData("""{ "Limits": [] }""", new int[0])]
    public void ReadsList(string text, int[] limits)
    {
        using var json =
            new MemoryStream(
                Encoding.UTF8.GetBytes(text)
            );

        Assert.Equal(
            limits,
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
            ).Values<int>("Limits")
        );
    }

    [Theory]
    [InlineData("""{ }""", "\"Limits\" is missing")]
    [InlineData("""{ "Limits": 3 }""", "\"Limits\" in the configuration is no list")]
    [InlineData("""{ "Limits": { "Day": 3 } }""", "\"Limits\" in the configuration is no list")]
    [InlineData("""{ "Limits": [3, "ten"] }""", "\"Limits:1\" in the configuration cannot be read as Int32")]
    [InlineData("""{ "Limits": [3, null] }""", "\"Limits:1\" is missing")]
    public void RefusesBrokenList(string text, string message)
    {
        using var json =
            new MemoryStream(
                Encoding.UTF8.GetBytes(text)
            );
        var settings =
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
            );

        Assert.Contains(
            message,
            Assert.Throws<InvalidOperationException>(() => settings.Values<int>("Limits")).Message
        );
    }

    [Theory]
    [InlineData("""{ "Limits": { "Ada": 3, "Bob": 10 } }""", "Ada=3, Bob=10")]
    [InlineData("""{ "Limits": { "404": 3 } }""", "404=3")]
    [InlineData("""{ "Limits": { } }""", "")]
    public void ReadsMap(string text, string limits)
    {
        using var json =
            new MemoryStream(
                Encoding.UTF8.GetBytes(text)
            );

        Assert.Equal(
            limits,
            string.Join(
                ", ",
                new ConfigurationSettings(
                    new ConfigurationBuilder()
                        .AddJsonStream(json)
                        .Build()
                ).ValueMap<int>("Limits")
                    .Select(limit => $"{limit.Key}={limit.Value}")
            )
        );
    }

    [Theory]
    [InlineData("""{ }""", "\"Limits\" is missing")]
    [InlineData("""{ "Limits": 3 }""", "\"Limits\" in the configuration is no object")]
    [InlineData("""{ "Limits": [3, 5] }""", "\"Limits\" in the configuration is no object")]
    [InlineData("""{ "Limits": [] }""", "\"Limits\" in the configuration is no object")]
    [InlineData("""{ "Limits": { "Ada": "ten" } }""", "\"Limits:Ada\" in the configuration cannot be read as Int32")]
    [InlineData("""{ "Limits": { "Ada": { "Day": 3 } } }""", "\"Limits:Ada\" is missing")]
    public void RefusesBrokenMap(string text, string message)
    {
        using var json =
            new MemoryStream(
                Encoding.UTF8.GetBytes(text)
            );
        var settings =
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
            );

        Assert.Contains(
            message,
            Assert.Throws<InvalidOperationException>(() => settings.ValueMap<int>("Limits")).Message
        );
    }

    [Fact]
    public void RefusesNameOfObject()
    {
        var settings =
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddInMemoryCollection([new("Login:Secret", "abc")])
                    .Build()
            );

        Assert.Equal(
            "The setting \"Login\" is missing in the configuration.",
            Assert.Throws<InvalidOperationException>(() => settings.Value("Login")).Message
        );
    }
}
