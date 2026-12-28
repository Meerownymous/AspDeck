using AspDeck.Azure;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Xunit;

namespace AspDeck.Tests.Azure;

public sealed class AzureTargetTests
{
    [Fact]
    public async Task WritesToConsoleAloneOutsideAzure()
    {
        using var app =
            new TestedApp(
                new Log(
                    new ConsoleTarget(),
                    new AzureTarget()
                )
            );

        await app.StartAsync();

        Assert.IsType<ConsoleLoggerProvider>(
            Assert.Single(app.Services.GetServices<ILoggerProvider>())
        );
    }
}
