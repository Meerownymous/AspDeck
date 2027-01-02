using System.Net;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class AllowedRequestsTests
{
    [Theory]
    [InlineData("cookie", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("cookie", "https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("cookie", "https://api.example", HttpStatusCode.OK)]
    [InlineData("cookie", "", HttpStatusCode.OK)]
    [InlineData("basic", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("basic", "https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("basic", "https://api.example", HttpStatusCode.OK)]
    [InlineData("basic", "", HttpStatusCode.OK)]
    [InlineData("token", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("token", "https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("token", "https://api.example", HttpStatusCode.OK)]
    [InlineData("none", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("none", "https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("none", "https://api.example", HttpStatusCode.OK)]
    [InlineData("none", "", HttpStatusCode.OK)]
    public async Task PassBesideBuiltInCheck(string login, string origin, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AllowedRequests(request => request.Request.Headers.Origin == "https://partner.example"),
                        new Routes(
                            new Post("/orders", () => "Ordered"),
                            login switch
                            {
                                "cookie" => new Closed(new RoleGivingCookieLogin()),
                                "basic" =>
                                    new Closed(
                                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea")))
                                    ),
                                "token" => new Closed(new ShopTokenLogin()),
                                _ => new JoinedRoute()
                            }
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "https://api.example/orders")
                    {
                        Headers = { { "Origin", origin } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("smart", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("smart", "https://www.shop.example", HttpStatusCode.Forbidden)]
    [InlineData("smart", "https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("none", "https://partner.example", HttpStatusCode.OK)]
    [InlineData("none", "https://www.shop.example", HttpStatusCode.OK)]
    [InlineData("none", "https://thief.example", HttpStatusCode.Forbidden)]
    public async Task KeepRulesOfAllowedOrigins(string withoutCookies, string origin, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        withoutCookies == "smart"
                            ? new AllowedOrigins("https://www.shop.example")
                                .WithoutCookies()
                            : new AllowedOrigins("https://www.shop.example"),
                        new AllowedRequests(async request =>
                        {
                            await Task.Yield();
                            return request.Request.Headers.Origin == "https://partner.example";
                        }),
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
                        Headers = { { "Origin", origin }, { "Sec-Fetch-Site", "cross-site" } }
                    }
                )
            ).Status
        );

    [Fact]
    public async Task TakeMethodsOfApp()
    {
        bool IsPartner(HttpContext request) => request.Request.Headers.Origin == "https://partner.example";
        async Task<bool> IsLatePartner(HttpContext request)
        {
            await Task.Yield();
            return IsPartner(request);
        }
        var statuses = new List<HttpStatusCode>();
        foreach (var allowedRequests in new[] { new AllowedRequests(IsPartner), new AllowedRequests(IsLatePartner) })
            statuses.Add(
                (
                    await new HostAnswers(
                        new TestedApp(
                            allowedRequests,
                            new Routes(new Post("/orders", () => "Ordered"))
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/orders")
                        {
                            Headers = { { "Origin", "https://partner.example" } }
                        }
                    )
                ).Status
            );

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK], statuses);
    }

    [Fact]
    public async Task KeepOutIfFunctionFails() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AllowedRequests(bool (_) => throw new TimeoutException()),
                        new Routes(new Post("/orders", () => "Ordered"))
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Origin", "https://thief.example" } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LetProviderAnswer(bool allowedRequestsComeFirst)
    {
        var allowedRequests = new AllowedRequests(_ => false);
        var routes =
            new Routes(
                new ProviderRoutes(
                    new OpenIdLogin(new ShopSettings()),
                    new Get("/orders", () => "Green tea")
                )
            );
        using var provider = new ProviderApp("ada");
        using var app = new ProviderAskingApp(provider, allowedRequestsComeFirst ? [allowedRequests, routes] : [routes, allowedRequests]);
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new BrowserAnswers(app, provider)
                .Answer("/login?returnUrl=/orders")
        );
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.Forbidden)]
    public async Task CanAskForTokenOfAspNet(bool sendsToken, HttpStatusCode status)
    {
        using var app =
            new TestedApp(
                new AsIngredient(builder => builder.Services.AddAntiforgery()),
                new AllowedRequests(request =>
                    request.RequestServices
                        .GetRequiredService<IAntiforgery>()
                        .IsRequestValidAsync(request)
                ),
                new Routes(
                    new Get("/token", (HttpContext request, IAntiforgery tokens) =>
                        tokens.GetAndStoreTokens(request).RequestToken
                    ),
                    new Post("/orders", () => "Ordered")
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var token = await client.GetAsync("/token");
        using var request =
            new HttpRequestMessage(HttpMethod.Post, "/orders")
            {
                Headers =
                {
                    { "Origin", "https://partner.example" },
                    { "Cookie", token.Headers.GetValues("Set-Cookie") },
                    { "RequestVerificationToken", sendsToken ? await token.Content.ReadAsStringAsync() : "" }
                }
            };
        using var response = await client.SendAsync(request);

        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public void RefuseSecondFunction() =>
        Assert.StartsWith(
            "An app can have one ingredient for the allowed requests",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new AllowedRequests(_ => true),
                    new AllowedRequests(_ => true)
                ).Services
            ).Message
        );
}
