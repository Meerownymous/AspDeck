using System.Collections.Concurrent;
using System.Net;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RequestCheckTests
{
    [Theory]
    [InlineData("cross-site", HttpStatusCode.Forbidden)]
    [InlineData("same-site", HttpStatusCode.Forbidden)]
    [InlineData("same-origin", HttpStatusCode.OK)]
    public async Task TurnsDownPostOfOtherWebsite(string sender, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new RoleGivingCookieLogin(),
                                new Post("/orders", () => "Ordered")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Sec-Fetch-Site", sender } } }
                )
            ).Status
        );

    [Fact]
    public async Task ChecksOpenRoutesBesideCookieLogin() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/orders", () => "Ordered"),
                            new Closed(new RoleGivingCookieLogin())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Sec-Fetch-Site", "cross-site" } } }
                )
            ).Status
        );

    [Fact]
    public async Task LetsProgramWithBasicAuthPass() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    "green tea",
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                ),
                                new Post("/orders", () => "Ordered")
                            ),
                            new Closed(new RoleGivingCookieLogin())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                )
            ).Status
        );

    [Theory]
    [InlineData("cross-site", HttpStatusCode.Forbidden)]
    [InlineData("same-site", HttpStatusCode.Forbidden)]
    [InlineData("same-origin", HttpStatusCode.OK)]
    [InlineData("", HttpStatusCode.OK)]
    public async Task ChecksRequestsWithBasicAuthOfBrowser(string sender, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    "green tea",
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                ),
                                new Post("/orders", () => "Ordered")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Sec-Fetch-Site", sender } } }
                )
            ).Status
        );

    [Theory]
    [InlineData("without login")]
    [InlineData("with token")]
    public async Task ChecksNothingWithoutLoginOfBrowser(string login) =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/orders", () => "Ordered"),
                            login == "with token" ? new Closed(new ShopTokenLogin()) : new JoinedRoute()
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Sec-Fetch-Site", "cross-site" } } }
                )
            ).Status
        );

    [Fact]
    public async Task LogsRefusedRequest()
    {
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(new Closed(new RoleGivingCookieLogin())),
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Origin", "https://thief.example" } } }
        );

        Assert.Contains(
            "Information: The app refused POST /orders of the origin \"https://thief.example\". ",
            messages
        );
    }
}
