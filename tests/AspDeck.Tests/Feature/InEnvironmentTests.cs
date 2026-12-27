using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Host;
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
        await new HostAnswers(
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
            )
        ).Answer("/orders");

        Assert.StartsWith(
            level,
            Assert.Single(messages, message => message.Contains("sold out"))
        );
    }
}
