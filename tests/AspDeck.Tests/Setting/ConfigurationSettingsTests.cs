using AspDeck.Setting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class ConfigurationSettingsTests
{
    [Fact]
    public void ReadsValueOfNestedObject() =>
        Assert.Equal(
            "abc",
            new JsonSettings("""{ "Login": { "Secret": "abc" } }""")
                .Value("Login:Secret")
        );

    [Fact]
    public void RefusesNameOfObject() =>
        Assert.Equal(
            "The setting \"Login\" is missing in the JSON.",
            Assert.Throws<InvalidOperationException>(() =>
                new JsonSettings("""{ "Login": { "Secret": "abc" } }""")
                    .Value("Login")
            ).Message
        );

    [Theory]
    [InlineData("""{ "Limits": [3, 5] }""", new[] { 3, 5 })]
    [InlineData("""{ "Limits": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10] }""", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
    [InlineData("""{ "Limits": [] }""", new int[0])]
    public void ReadsList(string json, int[] limits) =>
        Assert.Equal(
            limits,
            new JsonSettings(json)
                .Values<int>("Limits")
        );

    [Theory]
    [InlineData("""{ }""", "\"Limits\" is missing")]
    [InlineData("""{ "Limits": 3 }""", "\"Limits\" in the JSON is no list")]
    [InlineData("""{ "Limits": { "Day": 3 } }""", "\"Limits\" in the JSON is no list")]
    [InlineData("""{ "Limits": [3, "ten"] }""", "\"Limits:1\" in the JSON cannot be read as Int32")]
    [InlineData("""{ "Limits": [3, null] }""", "\"Limits:1\" is missing")]
    public void RefusesBrokenList(string json, string message) =>
        Assert.Contains(
            message,
            Assert.Throws<InvalidOperationException>(() =>
                new JsonSettings(json)
                    .Values<int>("Limits")
            ).Message
        );

    [Theory]
    [InlineData("""{ "Limits": { "Ada": 3, "Bob": 10 } }""", new[] { "Ada", "Bob" }, new[] { 3, 10 })]
    [InlineData("""{ "Limits": { "404": 3 } }""", new[] { "404" }, new[] { 3 })]
    [InlineData("""{ "Limits": { } }""", new string[0], new int[0])]
    public void ReadsMap(string json, string[] names, int[] limits) =>
        Assert.Equal(
            names.Zip(limits, KeyValuePair.Create),
            new JsonSettings(json)
                .ValueMap<int>("Limits")
        );

    [Theory]
    [InlineData("""{ }""", "\"Limits\" is missing")]
    [InlineData("""{ "Limits": 3 }""", "\"Limits\" in the JSON is no object")]
    [InlineData("""{ "Limits": [3, 5] }""", "\"Limits\" in the JSON is no object")]
    [InlineData("""{ "Limits": [] }""", "\"Limits\" in the JSON is no object")]
    [InlineData("""{ "Limits": { "Ada": "ten" } }""", "\"Limits:Ada\" in the JSON cannot be read as Int32")]
    [InlineData("""{ "Limits": { "Ada": { "Day": 3 } } }""", "\"Limits:Ada\" is missing")]
    public void RefusesBrokenMap(string json, string message) =>
        Assert.Contains(
            message,
            Assert.Throws<InvalidOperationException>(() =>
                new JsonSettings(json)
                    .ValueMap<int>("Limits")
            ).Message
        );

    [Fact]
    public void ReadsEmptyMapOfConfigurationSection()
    {
        using var json = new MemoryStream("""{ "Orders": { "Limits": { } } }"""u8.ToArray());

        Assert.Empty(
            new ConfigurationSettings(
                new ConfigurationBuilder()
                    .AddJsonStream(json)
                    .Build()
                    .GetSection("Orders")
            ).ValueMap<int>("Limits")
        );
    }
}
