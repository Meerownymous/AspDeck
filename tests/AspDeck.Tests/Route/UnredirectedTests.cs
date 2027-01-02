using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class UnredirectedTests
{
    [Theory]
    [InlineData("GET", "/state", HttpStatusCode.OK)]
    [InlineData("GET", "/State/", HttpStatusCode.OK)]
    [InlineData("GET", "/shop/state", HttpStatusCode.OK)]
    [InlineData("GET", "/shop", HttpStatusCode.OK)]
    [InlineData("GET", "/shop/", HttpStatusCode.OK)]
    [InlineData("POST", "/state", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/state//", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "//state", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/state/orders", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/orders", HttpStatusCode.TemporaryRedirect)]
    public async Task AnswersOverHttp(string method, string path, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Https(),
                        new Routes(
                            new RouteGroup("/state",
                                new Get("/", () => "Green tea")
                                    .Unredirected(),
                                new Post("/", () => "Saved")
                            ),
                            new RouteGroup("/shop",
                                new Unredirected(
                                    new Get("/", () => "Green tea"),
                                    new Get("state", () => "Green tea")
                                )
                            ),
                            new Get("/{**page}", (string page) => page)
                        )
                    )
                ).Answer(new HttpRequestMessage(new HttpMethod(method), $"http://shop.example{path}"))
            ).Status
        );
    }

    [Fact]
    public async Task AnswersStrangerOverHttpInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        var answers = new List<Answer>();
        foreach (var ingredients in
            new AllPermutations<IIngredient>(
                new Https(),
                new Routes(
                    new Open(
                        new EveryoneAccess(),
                        new Get("/health", () => "ok")
                            .Unredirected()
                            .Unlimited()
                    ),
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/{page}", (string page) => page)
                    )
                ),
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy)
                ),
                new OnError(_ => Results.Text("Sorry"))
            )
        )
        {
            using var app = new TestedApp(ingredients);
            await app.StartAsync();
            answers.Add(
                await new RepeatingAnswers(3, new RunningAnswers(app))
                    .Answer("http://10.0.0.4/health")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "ok"), PERMUTATIONS_OF_FIVE),
            answers
        );
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK, "Healthy")]
    [InlineData(false, HttpStatusCode.ServiceUnavailable, "Unhealthy")]
    public async Task AnswersOverHttpWithHealthChecksOfAspNet(bool isHealthy, HttpStatusCode status, string text)
    {
        using var app =
            new TestedApp(
                new Https(),
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new AsRoute(
                        builder =>
                            builder.Services
                                .AddHealthChecks()
                                .AddCheck(
                                    "disk",
                                    () => isHealthy ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy()
                                ),
                        endpoints => endpoints.MapHealthChecks("/health")
                    ).Unredirected()
                        .Unlimited()
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(status, text),
            await new RepeatingAnswers(3, new RunningAnswers(app))
                .Answer("http://10.0.0.4/health")
        );
    }

    [Fact]
    public async Task RefusesPathWithParameter()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup("/shop/{id}",
                        new Get("/state", () => "Green tea")
                            .Unredirected()
                    )
                )
            );

        Assert.Contains(
            "/shop/{id}/state is Unredirected, and its path has a parameter.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
