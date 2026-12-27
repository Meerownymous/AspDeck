using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class NoLoggingTests
{
    [Fact]
    public async Task KeepsAnsweredExceptionOutOfLog()
    {
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new FailingApp("Production", messages, new OnError(new NoLogging()))
        ).Answer("/orders");

        Assert.DoesNotContain(messages, message => message.Contains("sold out"));
    }

    [Fact]
    public async Task LogsExceptionIfAnswerFails()
    {
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new FailingApp(
                "Production",
                messages,
                new OnError(_ => throw new TimeoutException(), new NoLogging())
            )
        ).Answer("/orders");

        Assert.Contains(messages, message => message.Contains("sold out"));
    }

    [Fact]
    public async Task RefusesSecondLoggingBeforeStart()
    {
        using var app =
            new FailingApp(
                "Production",
                new ConcurrentQueue<string>(),
                new OnError(new NoLogging(), new NoLogging())
            );

        Assert.Contains(
            "Production",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
