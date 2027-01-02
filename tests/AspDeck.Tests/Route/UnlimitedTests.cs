using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class UnlimitedTests
{
    [Theory]
    [InlineData("/open", HttpStatusCode.OK)]
    [InlineData("/wrapped", HttpStatusCode.OK)]
    [InlineData("/counted", HttpStatusCode.TooManyRequests)]
    public async Task CountsForNoLimit(string path, HttpStatusCode status)
    {
        using var app =
            new TestedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Limited(
                        1,
                        TimeSpan.FromMinutes(1),
                        new Get("/open", () => "Green tea")
                            .Unlimited(),
                        new Unlimited(new Get("/wrapped", () => "Green tea")),
                        new Get("/counted", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            status,
            (
                await new RepeatingAnswers(4, new RunningAnswers(app))
                    .Answer(path)
            ).Status
        );
    }
}
