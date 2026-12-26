using AspDeck.Ingredient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Azure.Tests;

public sealed class ConsoleAndAzureTargetTests
{
    [Fact]
    public async Task WritesLastLine()
    {
        var line = $"Closed {Guid.NewGuid()}";
        var app =
            new AzureApp(
                """{ "AzureDriveEnabled": true, "AzureDriveTraceLevel": "Information" }""",
                new Url("http://127.0.0.1:0"),
                new Log(new ConsoleAndAzureTarget())
            );
        await app.StartAsync();
        app.Services
            .GetRequiredService<ILogger<IIngredient>>()
            .LogInformation("{Line}", line);
        app.Dispose();

        Assert.Contains(
            line,
            new AppServiceLog()
                .Str()
        );
    }

    [Fact]
    public async Task WritesWhyAppDoesNotStart()
    {
        var reason = $"No shop {Guid.NewGuid()}";
        using var app =
            new AzureApp(
                """{ "AzureDriveEnabled": true, "AzureDriveTraceLevel": "Information" }""",
                new Log(new ConsoleAndAzureTarget()),
                new AsIngredient(_ => throw new TimeoutException(reason))
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Contains(
            reason,
            new AppServiceLog()
                .Str()
        );
    }

    [Fact]
    public async Task StartsWhileFileLogIsOff()
    {
        using var app =
            new AzureApp(
                """{ "AzureDriveEnabled": false }""",
                new Url("http://127.0.0.1:0"),
                new Log(new ConsoleAndAzureTarget())
            );

        Assert.Null(
            await Record.ExceptionAsync(() => app.StartAsync())
        );
    }
}
