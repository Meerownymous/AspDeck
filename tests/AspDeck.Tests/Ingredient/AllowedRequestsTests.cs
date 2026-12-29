using System.Net;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Request;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using AspDeck.Tests.Request;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class AllowedRequestsTests
{
    [Theory]
    [InlineData("https://partner.example", HttpStatusCode.OK)]
    [InlineData("https://thief.example", HttpStatusCode.Forbidden)]
    public async Task ReplaceBuiltInRule(string origin, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AllowedRequests(new PartnerAllowingRule(new SameOriginRule())),
                        new Routes(
                            new Post("/orders", () => "Ordered"),
                            new Closed(new RoleGivingCookieLogin())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Sec-Fetch-Site", "cross-site" }, { "Origin", origin } }
                    }
                )
            ).Status
        );

    [Fact]
    public async Task HoldWithoutCookieLogin() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(new Get("/orders", () => "Green tea")),
                        new AllowedRequests(_ => false)
                    )
                ).Answer("/orders")
            ).Status
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LetProviderAnswer(bool ruleComesFirst)
    {
        var rule = new AllowedRequests(new SameOriginRule());
        var routes =
            new Routes(
                new Closed(
                    new OpenIdLogin(new ShopSettings()),
                    new Get("/orders", () => "Green tea")
                )
            );
        using var provider = new ProviderApp("ada");
        using var app = new ProviderAskingApp(provider, ruleComesFirst ? [rule, routes] : [routes, rule]);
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
                    { "Cookie", token.Headers.GetValues("Set-Cookie") },
                    { "RequestVerificationToken", sendsToken ? await token.Content.ReadAsStringAsync() : "" }
                }
            };
        using var response = await client.SendAsync(request);

        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public void RefuseSecondRule() =>
        Assert.StartsWith(
            "An app can have one ingredient for the request rule",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new AllowedRequests(_ => true),
                    new AllowedRequests(_ => true)
                ).Services
            ).Message
        );
}
