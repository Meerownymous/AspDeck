using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class LoggingTests
{
    [Fact]
    public async Task LogsOnceAtGivenLevel()
    {
        var messages = new ConcurrentQueue<string>();
        using var app =
            new FailingApp(
                "Production",
                messages,
                new OnError(new Logging(LogLevel.Critical))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.StartsWith(
            "Critical",
            Assert.Single(messages, message => message.Contains("sold out"))
        );
    }
}
