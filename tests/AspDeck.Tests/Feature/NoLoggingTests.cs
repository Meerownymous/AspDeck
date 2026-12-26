using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Tests.Ingredient;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class NoLoggingTests
{
    [Fact]
    public async Task KeepsAnsweredExceptionOutOfLog()
    {
        var url = new UnusedUrl()
            .Str();
        var messages = new ConcurrentQueue<string>();
        using var client = new HttpClient();
        using var app = new FailingApp("Production", url, messages, new OnError(new NoLogging()));
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.DoesNotContain(messages, message => message.Contains("sold out"));
    }

    [Fact]
    public async Task LogsExceptionIfAnswerFails()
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
                new OnError(_ => throw new TimeoutException(), new NoLogging())
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Contains(messages, message => message.Contains("sold out"));
    }

    [Fact]
    public async Task RefusesSecondLoggingBeforeStart()
    {
        using var app =
            new FailingApp(
                "Production",
                new UnusedUrl()
                    .Str(),
                new ConcurrentQueue<string>(),
                new OnError(new NoLogging(), new NoLogging())
            );

        Assert.Contains(
            "Production",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
