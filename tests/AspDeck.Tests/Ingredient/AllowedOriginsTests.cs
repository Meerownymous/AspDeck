using System.Net;
using System.Net.Http.Json;
using System.Text;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Request;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Tonga.IO;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class AllowedOriginsTests
{
    [Theory]
    [InlineData("https://shop.example")]
    [InlineData("http://localhost:3000")]
    public async Task LetNamedWebsiteCall(string origin) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CorsCheckingAnswers(
                origin,
                new TestedApp(
                    new AllowedOrigins("https://shop.example", "http://localhost:3000"),
                    new Routes(new Get("/orders", () => "Green tea"))
                )
            ).Answer("/orders")
        );

    [Theory]
    [InlineData("https://thief.example")]
    [InlineData("http://shop.example")]
    [InlineData("https://shop.example:8443")]
    [InlineData("https://www.shop.example")]
    [InlineData("https://shop.example.thief.example")]
    [InlineData("null")]
    public async Task TellNothingToOtherWebsite(string origin)
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://shop.example"),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var question =
            await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Options, "/orders")
                {
                    Headers = { { "Origin", origin }, { "Access-Control-Request-Method", "GET" } }
                }
            );
        using var answer =
            await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Origin", origin } } }
            );

        Assert.Equal(
            (HttpStatusCode.NoContent, "Green tea", false),
            (
                question.StatusCode,
                await answer.Content.ReadAsStringAsync(),
                question.Headers
                    .Concat(answer.Headers)
                    .Any(header => header.Key.StartsWith("Access-Control-"))
            )
        );
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task AllowEveryMethodAndHeader(string method) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Changed"),
            await new CorsCheckingAnswers(
                "https://shop.example",
                new TestedApp(
                    new AllowedOrigins("https://shop.example"),
                    new Routes(
                        new Put("/orders/7", () => "Changed"),
                        new Patch("/orders/7", () => "Changed"),
                        new Delete("/orders/7", () => "Changed")
                    )
                )
            ).Answer(
                new HttpRequestMessage(new HttpMethod(method), "/orders/7")
                {
                    Headers = { { "X-Shop", "7" } },
                    Content = JsonContent.Create("Green tea")
                }
            )
        );

    [Fact]
    public async Task LetNamedWebsiteCallInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        using var folder = new TempDirectory();
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new AllowedOrigins("https://shop.example"),
                new Https(),
                new StaticFiles(),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Put("/orders/7", () => "Changed")
                    ),
                    new Closed(new RoleGivingCookieLogin())
                ),
                new AsIngredient(
                    builder =>
                        builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy),
                    Place.BeforeFiles,
                    app => app.UseWelcomePage("/welcome")
                )
            )
        )
            answers.Add(
                await new CredentialsSendingAnswers(
                    "ada",
                    "tea",
                    new CorsCheckingAnswers(
                        "https://shop.example",
                        new FrontendApp(folder, [("wwwroot/index.html", "<h1>Tea</h1>")], ingredients)
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Put, "https://api.example/orders/7")
                )
            );

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "Changed"), PERMUTATIONS_OF_FIVE),
            answers
        );
    }

    [Fact]
    public async Task LeaveCallOverHttpBlocked() =>
        Assert.Contains(
            "307",
            (
                await Assert.ThrowsAsync<HttpRequestException>(() =>
                    new CorsCheckingAnswers(
                        "https://shop.example",
                        new TestedApp(
                            new AllowedOrigins("https://shop.example"),
                            new Https(),
                            new Routes(new Get("/orders", () => "Green tea"))
                        )
                    ).Answer("http://api.example/orders")
                )
            ).Message
        );

    [Theory]
    [InlineData("/welcome", HttpStatusCode.OK)]
    [InlineData("/closed", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", HttpStatusCode.Forbidden)]
    [InlineData("/unknown", HttpStatusCode.NotFound)]
    [InlineData("/failing", HttpStatusCode.InternalServerError)]
    [InlineData("/broken", HttpStatusCode.InternalServerError)]
    public async Task LetNamedWebsiteReadEveryStatus(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    "tea",
                    new CorsCheckingAnswers(
                        "https://shop.example",
                        new TestedApp(
                            new Routes(
                                new Get("/failing", string () => throw new InvalidOperationException("No tea")),
                                new Closed(
                                    new BasicAuthLogin(new GivenSettings(("ClientId", "eve"), ("Secret", "coffee"))),
                                    new Get("/closed", () => "Green tea")
                                ),
                                new Closed(
                                    new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                                    new Open(
                                        new RoleAccess("admin"),
                                        new Get("/admin", () => "Green tea")
                                    )
                                )
                            ),
                            new AsIngredient(
                                Place.BeforeFiles,
                                app =>
                                {
                                    app.UseWelcomePage("/welcome");
                                    app.Map(
                                        "/broken",
                                        broken => broken.Run(_ => throw new InvalidOperationException("No tea"))
                                    );
                                }
                            ),
                            new AllowedOrigins("https://shop.example")
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("https://www.shop.example", HttpStatusCode.OK)]
    [InlineData("https://blog.shop.example", HttpStatusCode.Forbidden)]
    public async Task LetNamedWebsiteChangeWithCookie(string origin, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new AllowedOrigins("https://www.shop.example"),
                        new Routes(
                            new Closed(
                                new RoleGivingCookieLogin(),
                                new Post("/orders", () => "Ordered")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Origin", origin }, { "Sec-Fetch-Site", "same-site" } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("argument", false)]
    [InlineData("smart", false)]
    [InlineData("none", true)]
    public async Task LetPageSendCookies(string withoutCookies, bool allowed)
    {
        using var app =
            new TestedApp(
                withoutCookies switch
                {
                    "argument" => new AllowedOrigins(["https://www.shop.example"], new NoCookies()),
                    "smart" =>
                        new AllowedOrigins("https://www.shop.example")
                            .WithoutCookies(),
                    _ => new AllowedOrigins("https://www.shop.example")
                },
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "/orders")
                {
                    Headers = { { "Origin", "https://www.shop.example" } }
                }
            );

        Assert.Equal(
            (true, allowed),
            (
                response.Headers.Contains("Access-Control-Allow-Origin"),
                response.Headers.Contains("Access-Control-Allow-Credentials")
            )
        );
    }

    [Fact]
    public void StayAsTheyAreBesideTheirSmart()
    {
        var origins = new AllowedOrigins("https://www.shop.example");
        var cookielessOrigins = origins.WithoutCookies();
        using var app = new TestedApp(origins);
        using var cookielessApp = new TestedApp(cookielessOrigins);

        Assert.Equal(
            (true, false),
            (
                app.Services
                    .GetRequiredKeyedService<CorsPolicy>(typeof(AllowedOrigins))
                    .SupportsCredentials,
                cookielessApp.Services
                    .GetRequiredKeyedService<CorsPolicy>(typeof(AllowedOrigins))
                    .SupportsCredentials
            )
        );
    }

    [Theory]
    [InlineData("argument and smart")]
    [InlineData("smart and further feature")]
    [InlineData("further feature and smart twice")]
    public void AddFeaturesInEveryOrder(string order)
    {
        using var app =
            new TestedApp(
                order switch
                {
                    "argument and smart" =>
                        new AllowedOrigins(["https://www.shop.example"], new LocationExposingFeature())
                            .WithoutCookies(),
                    "smart and further feature" =>
                        new AllowedOrigins(
                            new AllowedOrigins("https://www.shop.example")
                                .WithoutCookies(),
                            new LocationExposingFeature()
                        ),
                    _ =>
                        new AllowedOrigins(
                            new AllowedOrigins("https://www.shop.example"),
                            new LocationExposingFeature()
                        ).WithoutCookies()
                            .WithoutCookies()
                }
            );
        var policy = app.Services.GetRequiredKeyedService<CorsPolicy>(typeof(AllowedOrigins));

        Assert.Equal(
            ("https://www.shop.example", false, "Location"),
            (
                string.Join(", ", policy.Origins),
                policy.SupportsCredentials,
                string.Join(", ", policy.ExposedHeaders)
            )
        );
    }

    [Fact]
    public async Task RefuseCookieOfPageWithoutCookies() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new AllowedOrigins("https://www.shop.example")
                            .WithoutCookies(),
                        new Routes(
                            new Closed(
                                new RoleGivingCookieLogin(),
                                new Post("/orders", () => "Ordered")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Origin", "https://www.shop.example" }, { "Sec-Fetch-Site", "same-site" } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("https://www.shop.example", HttpStatusCode.OK)]
    [InlineData("https://blog.shop.example", HttpStatusCode.Forbidden)]
    public async Task LetNamedWebsiteChangeWithoutCookies(string origin, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AllowedOrigins("https://www.shop.example")
                            .WithoutCookies(),
                        new Routes(
                            new Post("/wishes", () => "Wished"),
                            new Closed(new RoleGivingCookieLogin())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/wishes")
                    {
                        Headers = { { "Origin", origin }, { "Sec-Fetch-Site", "same-site" } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("smart", "text/plain", HttpStatusCode.Forbidden)]
    [InlineData("smart", "application/json", HttpStatusCode.OK)]
    [InlineData("none", "text/plain", HttpStatusCode.OK)]
    public async Task LetNamedWebsiteChangeWithBasicAuth(string withoutCookies, string media, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    "tea",
                    new TestedApp(
                        withoutCookies == "smart"
                            ? new AllowedOrigins("https://www.shop.example")
                                .WithoutCookies()
                            : new AllowedOrigins("https://www.shop.example"),
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                                new Post("/orders", () => "Ordered")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Origin", "https://www.shop.example" }, { "Sec-Fetch-Site", "cross-site" } },
                        Content = new StringContent("7", Encoding.UTF8, media)
                    }
                )
            ).Status
        );

    [Fact]
    public async Task LeaveLastWordToAllowedRequests() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new CorsCheckingAnswers(
                    "https://shop.example",
                    new TestedApp(
                        new AllowedOrigins("https://shop.example"),
                        new AllowedRequests(new SameOriginRule()),
                        new Routes(new Post("/orders", () => "Ordered"))
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                )
            ).Status
        );

    [Theory]
    [InlineData("/orders")]
    [InlineData("/failing")]
    [InlineData("/unknown")]
    public async Task TellCacheThatOriginCounts(string path)
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://shop.example"),
                new Routes(
                    new Get("/orders", () => "Green tea"),
                    new Get("/failing", string () => throw new InvalidOperationException("No tea"))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(["Origin"], response.Headers.Vary);
    }

    [Fact]
    public async Task NameOriginOnceInVary()
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://shop.example", "https://tea.example"),
                new Routes(
                    new Get("/orders", (HttpResponse response) =>
                    {
                        response.Headers.Vary = "Accept-Language";
                        return "Green tea";
                    })
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Origin", "https://tea.example" } } }
            );

        Assert.Equal(["Accept-Language", "Origin"], response.Headers.Vary);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Production", false)]
    public async Task TakeFeatureForOneEnvironment(string environment, bool readable)
    {
        using var app =
            new TestedApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new AllowedOrigins(
                    ["https://shop.example"],
                    new LocationExposingFeature()
                        .InDevelopment()
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Origin", "https://shop.example" } } }
            );

        Assert.Equal(
            readable,
            response.Headers.Contains("Access-Control-Expose-Headers")
        );
    }

    [Theory]
    [InlineData("*")]
    [InlineData("https://shop.example/orders")]
    public void RefuseNameWithoutOrigin(string name) =>
        Assert.StartsWith(
            $"\"{name}\" is no origin of a website.",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(new AllowedOrigins(name)).Services
            ).Message
        );

    [Fact]
    public void RefuseMissingName() =>
        Assert.StartsWith(
            "The AllowedOrigins name no website.",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(new AllowedOrigins()).Services
            ).Message
        );

    [Fact]
    public void RefuseSecondOne() =>
        Assert.StartsWith(
            "An app can have one ingredient for the calls from other websites",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new AllowedOrigins("https://shop.example"),
                    new AllowedOrigins("https://tea.example")
                ).Services
            ).Message
        );
}
