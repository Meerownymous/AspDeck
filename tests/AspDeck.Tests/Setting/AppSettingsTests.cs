using AspDeck.Ingredient;
using AspDeck.Setting;
using AspDeck.Testing;
using Microsoft.Extensions.Configuration.UserSecrets;
using Xunit;

namespace AspDeck.Tests.Setting;

public sealed class AppSettingsTests
{
    [Theory]
    [InlineData("Production", 3)]
    [InlineData("Staging", 5)]
    public void PrefersFileOfEnvironment(string environment, int limit) =>
        Assert.Equal(
            limit,
            new TestAppSettings(environment)
                .Value<int>("Orders:Limit")
        );

    [Theory]
    [InlineData("Development", "of the user")]
    [InlineData("Production", "of the file")]
    public void ReadsUserSecretsInDevelopmentAlone(string environment, string expectedSecret)
    {
        var secretsPath = PathHelper.GetSecretsPathFromSecretsId("aspdeck-tests");
        Directory.CreateDirectory(
            Path.Combine(secretsPath, "..")
        );
        File.WriteAllText(secretsPath, """{ "Login:Secret": "of the user" }""");
        var secret =
            new TestAppSettings(environment)
                .Value("Login:Secret");
        // The folder of user secrets belongs to the developer.
        File.Delete(secretsPath);

        Assert.Equal(expectedSecret, secret);
    }

    [Fact]
    public void PrefersEnvironmentVariableToFile()
    {
        Environment.SetEnvironmentVariable("Orders__Source", "variable");

        Assert.Equal(
            "variable",
            new TestAppSettings("Production")
                .Value("Orders:Source")
        );
    }

    [Fact]
    public void ReadsEnvironmentVariable()
    {
        Environment.SetEnvironmentVariable("AspDeckTests__Variable", "abc");

        Assert.Equal(
            "abc",
            new AppSettings()
                .Value("AspDeckTests:Variable")
        );
    }

    [Fact]
    public void NamesEnvironmentIfSettingIsMissing() =>
        Assert.Equal(
            "The setting \"Orders:Missing\" is missing in the environment Production.",
            Assert.Throws<InvalidOperationException>(() =>
                new TestAppSettings("Production")
                    .Value("Orders:Missing")
            ).Message
        );

    [Fact]
    public async Task KeepsAppWithMissingSettingFromStarting()
    {
        var settings = new AppSettings();
        using var app = new TestedApp(new Url(() => settings.Value("AspDeckTests:Missing")));

        Assert.Contains(
            "AspDeckTests:Missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
