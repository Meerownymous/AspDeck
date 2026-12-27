using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class LoggingTests
{
    [Fact]
    public async Task LogsOnceAtGivenLevel()
    {
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new FailingApp(
                "Production",
                messages,
                new OnError(new Logging(LogLevel.Critical))
            )
        ).Answer("/orders");

        Assert.StartsWith(
            "Critical",
            Assert.Single(messages, message => message.Contains("sold out"))
        );
    }
}
