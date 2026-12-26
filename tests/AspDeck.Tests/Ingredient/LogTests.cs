using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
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
    public async Task HoldsStartOfAppInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var messages = new ConcurrentQueue<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(new UnusedUrl().Str),
                new Routes(new Get("/hello", () => "Hello!")),
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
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
        using var app =
            new WebApp(
                new Log(
                    new ProviderTarget(() => NullLoggerProvider.Instance)
                )
            );

        Assert.Equal(
            [NullLoggerProvider.Instance],
            app.Services.GetServices<ILoggerProvider>()
        );
    }

    [Theory]
    [InlineData("Development", 1)]
    [InlineData("Production", 0)]
    public void KeepsTargetToItsEnvironment(string environment, int targetCount)
    {
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Log(
                    new ConsoleTarget()
                        .InDevelopment()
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
    public async Task RefusesSecondLog()
    {
        using var app = new WebApp(new Log(), new Log());

        Assert.Contains(
            "log, and this one has 2: Log, Log",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
