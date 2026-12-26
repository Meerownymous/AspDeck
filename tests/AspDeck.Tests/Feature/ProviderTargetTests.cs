using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class ProviderTargetTests
{
    [Fact]
    public async Task DisposesProviderWithApp()
    {
        var messages = new ConcurrentQueue<string>();
        var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(messages))
                )
            );
        await app.StartAsync();
        app.Services
            .GetRequiredService<ILogger<IIngredient>>()
            .LogInformation("Order sold");
        app.Dispose();

        Assert.Contains(messages, message => message.Contains("Order sold"));
    }
}
