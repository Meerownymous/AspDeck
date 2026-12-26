using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class ConsoleTargetTests
{
    [Fact]
    public void AddsConsoleProviderAlone()
    {
        using var app = new TestedApp(new Log(new ConsoleTarget()));

        Assert.IsType<ConsoleLoggerProvider>(
            Assert.Single(app.Services.GetServices<ILoggerProvider>())
        );
    }
}
