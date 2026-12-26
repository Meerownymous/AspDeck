using AspDeck.Azure;
using AspDeck.Feature;
using AspDeck.Ingredient;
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
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Log(
                    new ConsoleTarget(),
                    new AzureTarget()
                )
            );

        // An app whose log has no target that writes would throw here.
        await app.StartAsync();

        Assert.IsType<ConsoleLoggerProvider>(
            Assert.Single(app.Services.GetServices<ILoggerProvider>())
        );
    }
}
