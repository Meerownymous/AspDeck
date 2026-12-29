using System.Collections.Concurrent;
using System.Net;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.OpenId;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tonga.IO;
using Xunit;
using Url = AspDeck.Ingredient.Url;

namespace AspDeck.Tests.Ingredient;

public sealed class HttpsTests
{
    [Fact]
    public async Task LeadsToSamePageOverHttps()
    {
        using var app =
            new TestedApp(
                new Https(),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("http://shop.example/orders/gr%C3%BCn?sort=price%20up");

        Assert.Equal(
            "https://shop.example/orders/gr%C3%BCn?sort=price%20up",
            response.Headers.Location?.AbsoluteUri
        );
    }

    [Fact]
    public async Task RedirectsPostWithStatus307()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.TemporaryRedirect, ""),
            await new HostAnswers(
                new TestedApp(
                    new Https(),
                    new Routes(new Post("/orders", () => "Saved"))
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "http://shop.example/orders")
            )
        );
    }

    [Fact]
    public async Task LeadsToHttpsInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        using var folder = new TempDirectory();
        var locations = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Https(),
                new StaticFiles(),
                new FallbackPage(),
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea")
                    )
                ),
                new AsIngredient(Place.BeforeFiles, app => app.UseWelcomePage("/welcome"))
            )
        )
        {
            using var app =
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>"), ("wwwroot/app.js", "tea()")],
                    ingredients
                );
            await app.StartAsync();
            using var client = app.GetTestClient();
            foreach (var path in new[] { "app.js", "orders", "login", "unknown", "welcome" })
            {
                using var response = await client.GetAsync($"http://shop.example/{path}");
                locations.Add($"{response.Headers.Location}");
            }
        }

        Assert.Equal(
            Enumerable.Repeat(
                new[]
                {
                    "https://shop.example/app.js",
                    "https://shop.example/orders",
                    "https://shop.example/login",
                    "https://shop.example/unknown",
                    "https://shop.example/welcome"
                },
                PERMUTATIONS_OF_FIVE
            ).SelectMany(expected => expected),
            locations
        );
    }

    [Fact]
    public async Task AnswersOverHttps()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Https(),
                    new Routes(new Get("/orders", () => "Green tea"))
                )
            ).Answer("https://localhost/orders")
        );
    }

    [Fact]
    public async Task TellsBrowserToStayWithHttps()
    {
        using var app =
            new TestedApp(
                new Https(),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("https://shop.example/orders");

        Assert.Equal(
            ["max-age=2592000"],
            response.Headers.GetValues("Strict-Transport-Security")
        );
    }

    [Theory]
    [InlineData("http://shop.example/orders")]
    [InlineData("https://localhost/orders")]
    [InlineData("https://127.0.0.1/orders")]
    [InlineData("https://[::1]/orders")]
    public async Task TellsBrowserNothing(string url)
    {
        using var app =
            new TestedApp(
                new Https(),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(url);

        Assert.False(
            response.Headers.Contains("Strict-Transport-Security")
        );
    }

    [Theory]
    [InlineData("Development", "max-age=2592000")]
    [InlineData("Production", "max-age=2592000; includeSubDomains")]
    public async Task TakesFeatureForOneEnvironment(string environment, string header)
    {
        using var app =
            new TestedApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Https(
                    new Subdomains()
                        .InProduction()
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("https://shop.example/orders");

        Assert.Equal(
            [header],
            response.Headers.GetValues("Strict-Transport-Security")
        );
    }

    [Theory]
    [InlineData(365, "max-age=31536000; includeSubDomains")]
    [InlineData(0, "max-age=0; includeSubDomains")]
    public async Task TellsBrowserSpanAndSubdomains(int days, string header)
    {
        using var app =
            new TestedApp(
                new Https()
                    .For(
                        TimeSpan.FromDays(days)
                    ).WithSubdomains()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("https://shop.example/orders");

        Assert.Equal(
            [header],
            response.Headers.GetValues("Strict-Transport-Security")
        );
    }

    [Theory]
    [InlineData(-1_000)]
    [InlineData(500)]
    public async Task RefusesSpanWithoutSecond(int milliseconds)
    {
        using var app =
            new TestedApp(
                new Https()
                    .For(
                        TimeSpan.FromMilliseconds(milliseconds)
                    )
            );

        Assert.Contains(
            "HstsMaxAge",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("https://localhost:5002", "https://localhost:5003")]
    [InlineData("https://localhost:5003", "https://localhost:5002")]
    [InlineData("https://*:5002", "https://pipe:/shop")]
    [InlineData("https://*:5002", "https://*:0")]
    public async Task LeadsToLowestHttpsPortOfApp(string firstUrl, string secondUrl)
    {
        using var app =
            new TestedApp(
                new Url("http://localhost:5001"),
                new Url(firstUrl),
                new Url(secondUrl),
                new Https()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("http://localhost:5001/orders");

        Assert.Equal("https://localhost:5002/orders", $"{response.Headers.Location}");
    }

    [Fact]
    public async Task FindsAddressAddedAfterFirstRequest()
    {
        using var app =
            new TestedApp(
                new Https(),
                new AsIngredient(builder =>
                    builder.Services.AddSingleton<IHostedService>(services => new LateAddressLifecycle(services))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("http://localhost/orders");

        Assert.Equal("https://localhost:5002/orders", $"{response.Headers.Location}");
    }

    [Fact]
    public async Task LeadsToPortOfSetting()
    {
        using var app =
            new TestedApp(
                new Url("https://localhost:5002"),
                new Https(),
                new AsIngredient(builder => builder.Configuration["HTTPS_PORT"] = "8443")
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("http://shop.example/orders");

        Assert.Equal("https://shop.example:8443/orders", $"{response.Headers.Location}");
    }

    [Fact]
    public async Task RefusesUnreadablePort()
    {
        using var app =
            new TestedApp(
                new Https(),
                new AsIngredient(builder => builder.Configuration["HTTPS_PORT"] = "green tea")
            );

        Assert.Contains(
            "HTTPS_PORT",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task WarnsOnceOfGuessedPort()
    {
        var messages = new ConcurrentQueue<string>();
        using (
            var app =
                new TestedApp(
                    new Url("http://localhost:5001"),
                    new Https(),
                    new Log(
                        new ProviderTarget(() => new BufferingLoggerProvider(messages))
                    )
                )
        )
        {
            await app.StartAsync();
            using var client = app.GetTestClient();
            using var firstResponse = await client.GetAsync("/orders");
            using var secondResponse = await client.GetAsync("/orders");
        }

        Assert.Single(messages, message => message.StartsWith("Warning") && message.Contains("443"));
    }

    [Theory]
    [InlineData("https://localhost:5002", "0")]
    [InlineData("http://localhost:5001", "8443")]
    public async Task IsSilentWithKnownPort(string url, string port)
    {
        var messages = new ConcurrentQueue<string>();
        using (
            var app =
                new TestedApp(
                    new Https(),
                    new Url(url),
                    new AsIngredient(builder => builder.Configuration["HTTPS_PORT"] = port),
                    new Log(
                        new ProviderTarget(() => new BufferingLoggerProvider(messages))
                    )
                )
        )
            await app.StartAsync();

        Assert.DoesNotContain(messages, message => message.StartsWith("Warning"));
    }

    [Fact]
    public async Task LeadsToStandardPortSilentlyBehindProxy()
    {
        var messages = new ConcurrentQueue<string>();
        var locations = new List<string>();
        foreach (
            var ingredients in
            new IIngredient[] { new ReverseProxy("10.0.0.4"), new UncheckedReverseProxy() }
                .SelectMany(proxy => new AllPermutations<IIngredient>(proxy, new Https(), new StopAtWarnings()))
        )
        {
            using var app =
                new TestedApp(
                    new JoinedIngredient(ingredients),
                    new Log(
                        new ProviderTarget(() => new BufferingLoggerProvider(messages))
                    )
                );
            await app.StartAsync();
            using var client = app.GetTestClient();
            using var response = await client.GetAsync("http://shop.example/orders");
            locations.Add($"{response.Headers.Location}");
        }

        Assert.Equal(
            (0, "https://shop.example/orders"),
            (
                messages.Count(message => message.StartsWith("Warning")),
                Assert.Single(locations.Distinct())
            )
        );
    }

    [Fact]
    public async Task RefusesSecondOne()
    {
        using var app = new TestedApp(new Https(), new Https());

        Assert.Contains(
            "Https, Https",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
