using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Tests.Ingredient;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class LoggingTests
{
    [Fact]
    public async Task LogsOnceAtGivenLevel()
    {
        var url = new UnusedUrl()
            .Str();
        var messages = new ConcurrentQueue<string>();
        using var client = new HttpClient();
        using var app =
            new FailingApp(
                "Production",
                url,
                messages,
                new OnError(new Logging(LogLevel.Critical))
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.StartsWith(
            "Critical",
            Assert.Single(messages, message => message.Contains("sold out"))
        );
    }
}
