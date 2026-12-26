using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class LogTests
{
    [Fact]
    public async Task LogsStartInEveryIngredientOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var messages = new ConcurrentQueue<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(new UnusedUrl().Str),
                new Routes(new Get("/hello", () => "Hello!")),
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(messages))
                )
            )
        )
        {
            using var app = new WebApp(ingredients);
            await app.StartAsync();
        }

        Assert.Equal(
            PERMUTATIONS_OF_THREE,
            messages.Count(message => message.Contains("Application started"))
        );
    }

    [Fact]
    public void LeavesOutTargetsOfAspNet()
    {
        using var provider = new BufferingLoggerProvider(new ConcurrentQueue<string>());
        using var app =
            new WebApp(
                new Log(
                    new ProviderTarget(() => provider)
                )
            );

        Assert.Equal(
            [provider],
            app.Services.GetServices<ILoggerProvider>()
        );
    }

    [Theory]
    [InlineData("Development", 2)]
    [InlineData("Production", 1)]
    public void KeepsTargetToItsEnvironment(string environment, int targetCount)
    {
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Log(
                    new ConsoleTarget()
                        .InDevelopment(),
                    new ProviderTarget(() => new BufferingLoggerProvider(new ConcurrentQueue<string>()))
                )
            );

        Assert.Equal(
            targetCount,
            app.Services
                .GetServices<ILoggerProvider>()
                .Count()
        );
    }

    [Fact]
    public async Task RefusesEnvironmentWithoutTarget()
    {
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Staging" }),
                new Url(new UnusedUrl().Str),
                new Log(
                    new ConsoleTarget()
                        .InDevelopment()
                )
            );

        Assert.Contains(
            "no target that writes in the environment Staging",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesTargetThatNeverWrites()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Log(
                    new ProviderTarget(() => NullLoggerProvider.Instance)
                )
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task RefusesLevelOfNone()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new AsIngredient(builder => builder.Logging.AddFilter(_ => false)),
                new Log(new ConsoleTarget())
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task TellsOtherTargetsOfFailedTarget()
    {
        var messages = new ConcurrentQueue<string>();
        using var app =
            new WebApp(
                new Log(
                    new GivenTarget(_ => throw new TimeoutException("no log server")),
                    new ProviderTarget(() => new BufferingLoggerProvider(messages))
                )
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Single(messages, message => message.Contains("no log server"));
    }

    [Fact]
    public async Task KeepsProviderOfOtherIngredientInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var messages = new ConcurrentQueue<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(new UnusedUrl().Str),
                new AsIngredient(builder =>
                    builder.Logging.AddProvider(
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Log(new ConsoleTarget())
            )
        )
        {
            using var app = new WebApp(ingredients);
            await app.StartAsync();
        }

        Assert.Equal(
            PERMUTATIONS_OF_THREE,
            messages.Count(message => message.Contains("Application started"))
        );
    }

    [Fact]
    public async Task TellsTargetsOfBothLogsOfRefusal()
    {
        var firstMessages = new ConcurrentQueue<string>();
        var secondMessages = new ConcurrentQueue<string>();
        using var app =
            new WebApp(
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(firstMessages))
                ),
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(secondMessages))
                )
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Equal(
            [1, 1],
            [
                firstMessages.Count(message => message.Contains("this one has 2: Log, Log")),
                secondMessages.Count(message => message.Contains("this one has 2: Log, Log"))
            ]
        );
    }

    [Fact]
    public void KeepsConsoleOfFirstLog()
    {
        var builder = WebApplication.CreateBuilder([]);
        new JoinedIngredient(new Log(new ConsoleTarget()), new Log())
            .Configure(builder);

        Assert.Single(builder.Services, service => service.ServiceType == typeof(ILoggerProvider));
    }

    [Fact]
    public async Task RefusesSecondLog()
    {
        using var app = new WebApp(new Log(), new Log());

        Assert.Contains(
            "log, and this one has 2: Log, Log",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
