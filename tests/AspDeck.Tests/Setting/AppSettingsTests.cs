using AspDeck.Ingredient;
using AspDeck.Setting;
using Microsoft.AspNetCore.Builder;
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
            new AppSettings(
                WebApplication.CreateBuilder(
                    new WebApplicationOptions
                    {
                        EnvironmentName = environment,
                        ContentRootPath = Path.Combine(AppContext.BaseDirectory, "Setting", "App")
                    }
                )
            ).Value<int>("Orders:Limit")
        );

    [Theory]
    [InlineData("Development", "of the user")]
    [InlineData("Production", "of the file")]
    public void ReadsUserSecretsInDevelopmentAlone(string environment, string secret)
    {
        var secretsPath = PathHelper.GetSecretsPathFromSecretsId("aspdeck-tests");
        Directory.CreateDirectory(
            Path.Combine(secretsPath, "..")
        );
        File.WriteAllText(secretsPath, """{ "Login:Secret": "of the user" }""");

        Assert.Equal(
            secret,
            new AppSettings(
                WebApplication.CreateBuilder(
                    new WebApplicationOptions
                    {
                        ApplicationName = "AspDeck.Tests",
                        EnvironmentName = environment,
                        ContentRootPath = Path.Combine(AppContext.BaseDirectory, "Setting", "App")
                    }
                )
            ).Value("Login:Secret")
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
    public void NamesEnvironmentOfMissingSetting()
    {
        var settings =
            new AppSettings(
                WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" })
            );

        Assert.Equal(
            "The setting \"AspDeckTests:Missing\" is missing in the environment Production.",
            Assert.Throws<InvalidOperationException>(() => settings.Value("AspDeckTests:Missing")).Message
        );
    }

    [Fact]
    public async Task KeepsAppWithMissingSettingFromStarting()
    {
        var settings = new AppSettings();
        using var app = new WebApp(new Url(() => settings.Value("AspDeckTests:Missing")));

        Assert.Contains(
            "AspDeckTests:Missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
