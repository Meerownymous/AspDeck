using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing.Patterns;
using Xunit;

namespace AspDeck.Tests.Host;

// The tests of one collection take turns, for the error output is shared.
[Collection("Error output")]
public sealed class StartFailureLoggingHostTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LogsFailureAheadOfBuiltApp(int logPosition)
    {
        var messages = new ConcurrentQueue<string>();
        var ingredients =
            new List<IIngredient>
            {
                // The failing ingredient is part of another one.
                new JoinedIngredient(
                    new AsIngredient(_ => throw new TimeoutException("no secret"))
                )
            };
        ingredients.Insert(
            logPosition,
            new Log(
                new ProviderTarget(() => new BufferingLoggerProvider(messages))
            )
        );
        using var app =
            new StartFailureLoggingHost(
                () => WebApplication.CreateBuilder([]),
                new JoinedIngredient([.. ingredients])
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Single(messages, message => message.Contains("no secret"));
    }

    [Fact]
    public async Task PrintsReasonAtLogLevelOfNone()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new StartFailureLoggingHost(
                () => WebApplication.CreateBuilder([]),
                new JoinedIngredient(
                    new Routes(new Get("/silent/{id}/{id}", (string id) => id)),
                    new AsIngredient(builder => builder.Configuration["Logging:LogLevel:Default"] = "None"),
                    // On Windows ASP.NET has an event log that None leaves on.
                    new Log(new ConsoleTarget())
                )
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Contains("RoutePatternException", printed.ToString());
    }

    [Fact]
    public async Task PrintsReasonIfLogFails()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new StartFailureLoggingHost(
                () => WebApplication.CreateBuilder([]),
                new JoinedIngredient(
                    new Routes(new Get("/printed/{id}/{id}", (string id) => id)),
                    new Log(
                        new ProviderTarget(() => new DisposeRefusingLoggerProvider())
                    )
                )
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Matches("(?s)RoutePatternException.*TimeoutException", printed.ToString());
    }

    [Fact]
    public async Task PrintsReasonIfTargetIsNeverMade()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new StartFailureLoggingHost(
                () => WebApplication.CreateBuilder([]),
                new JoinedIngredient(
                    new Log(
                        new ProviderTarget(() => throw new TimeoutException("no log server"))
                    )
                )
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Contains("no log server", printed.ToString());
    }

    [Fact]
    public async Task ThrowsReasonIfLogFails()
    {
        using var app =
            new StartFailureLoggingHost(
                () => WebApplication.CreateBuilder([]),
                new JoinedIngredient(
                    new Routes(new Get("/orders/{id}/{id}", (string id) => id)),
                    new Log(
                        new ProviderTarget(() => new DisposeRefusingLoggerProvider())
                    )
                )
            );

        await Assert.ThrowsAsync<RoutePatternException>(() => app.StartAsync());
    }
}
