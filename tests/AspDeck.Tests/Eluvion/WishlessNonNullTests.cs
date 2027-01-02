using AspDeck.Eluvion;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class WishlessNonNullTests
{
    [Fact]
    public async Task LogsRefusalInCycle()
    {
        var failure = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new ErrorNotingLogger(failure))
                    )
                ),
                new Cycle(
                    "check",
                    TimeSpan.FromDays(1)
                ).Doing(new DatabaseCheck(new LambdaDatabase(_ => throw new TimeoutException())))
            );
        await app.StartAsync();

        Assert.Contains(
            "The work refused: Unavailable",
            await failure.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }
}
