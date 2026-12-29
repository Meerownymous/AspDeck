using System.Collections.Concurrent;
using System.Net;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class StopAtWarningsTests
{
    [Fact]
    public async Task RefusesMissingHttpsPortInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var messages = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new StopAtWarnings(),
                new Https(),
                new Url("http://localhost:5001")
            )
        )
        {
            using var app = new TestedApp(ingredients);
            messages.Add($"{await Record.ExceptionAsync(() => app.StartAsync())}");
        }

        Assert.Equal(
            PERMUTATIONS_OF_THREE,
            messages.Count(message => message.Contains("HTTPS_PORT"))
        );
    }

    [Fact]
    public async Task RefusesForwardedHeadersVariableInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var messages = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new StopAtWarnings(),
                new ReverseProxy("10.0.0.4"),
                new AsIngredient(builder => builder.Configuration["FORWARDEDHEADERS_ENABLED"] = "true")
            )
        )
        {
            using var app = new TestedApp(ingredients);
            messages.Add($"{await Record.ExceptionAsync(() => app.StartAsync())}");
        }

        Assert.Equal(
            PERMUTATIONS_OF_THREE,
            messages.Count(message => message.Contains("ASPNETCORE_FORWARDEDHEADERS_ENABLED"))
        );
    }

    [Fact]
    public async Task NamesEachReason()
    {
        using var app =
            new TestedApp(
                new StartWarning("No tea.", _ => true),
                new StopAtWarnings(),
                new StartWarning("No milk.", _ => false),
                new StartWarning("No sugar.", _ => true)
            );

        Assert.EndsWith(
            "No tea. No sugar.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task LogsReason()
    {
        var messages = new ConcurrentQueue<string>();
        using (
            var app =
                new TestedApp(
                    new StopAtWarnings(),
                    new StartWarning("No tea.", _ => true),
                    new Log(
                        new ProviderTarget(() => new BufferingLoggerProvider(messages))
                    )
                )
        )
            await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Contains(messages, message => message.StartsWith("Error") && message.Contains("No tea."));
    }

    [Fact]
    public async Task StartsAppWithoutReason()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new StopAtWarnings(),
                    new ReverseProxy("10.0.0.4"),
                    new Routes(new Get("/orders", () => "Green tea"))
                )
            ).Answer("/orders")
        );
    }
}
