using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class ProviderTargetTests
{
    [Fact]
    public async Task DisposesProviderWithApp()
    {
        var messages = new ConcurrentQueue<string>();
        var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(messages))
                )
            );
        await app.StartAsync();
        app.Dispose();

        Assert.Contains(messages, message => message.Contains("Application started"));
    }
}
