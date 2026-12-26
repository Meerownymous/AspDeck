using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class InEnvironmentTests
{
    [Theory]
    [InlineData("Development", "Information")]
    [InlineData("Staging", "Warning")]
    [InlineData("Production", "Critical")]
    [InlineData("Testing", "Error")]
    public async Task WorksInNamedEnvironmentAlone(string environment, string level)
    {
        var messages = new ConcurrentQueue<string>();
        using var app =
            new FailingApp(
                environment,
                messages,
                new OnError(
                    new Logging(LogLevel.Information)
                        .InDevelopment(),
                    new Logging(LogLevel.Warning)
                        .In("Staging"),
                    new Logging(LogLevel.Critical)
                        .InProduction()
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.StartsWith(
            level,
            Assert.Single(messages, message => message.Contains("sold out"))
        );
    }
}
