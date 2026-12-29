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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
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

    [Theory]
    [InlineData("GET", true)]
    [InlineData("HEAD", true)]
    [InlineData("OPTIONS", true)]
    [InlineData("POST", false)]
    [InlineData("PUT", false)]
    [InlineData("PATCH", false)]
    [InlineData("DELETE", false)]
    public async Task RefusesChangesOfOtherWebsiteAlone(string method, bool passes)
    {
        using var app =
            new TestedApp(
                new Routes(new Closed(new RoleGivingCookieLogin()))
            );
        await app.StartAsync();

        Assert.Equal(
            passes ? StatusCodes.Status404NotFound : StatusCodes.Status403Forbidden,
            (
                await app.GetTestServer()
                    .SendAsync(request =>
                    {
                        request.Request.Method = method;
                        request.Request.Headers["Sec-Fetch-Site"] = "cross-site";
                    })
            ).Response.StatusCode
        );
    }

    [Theory]
    [InlineData("shop.example", "same-origin", "https://other.example", true)]
    [InlineData("shop.example", "same-origin", "null", true)]
    [InlineData("shop.example", "none", "", true)]
    [InlineData("shop.example", "same-site", "https://shop.example", false)]
    [InlineData("shop.example", "cross-site", "", false)]
    [InlineData("shop.example", "same-origin, same-origin", "", false)]
    [InlineData("shop.example", "", "", true)]
    [InlineData("shop.example", "", "https://shop.example", true)]
    [InlineData("shop.example", "", "http://shop.example", true)]
    [InlineData("shop.example", "", "https://SHOP.example", true)]
    [InlineData("shop.example", "", "https://shop.example:8443", false)]
    [InlineData("shop.example", "", "https://api.shop.example", false)]
    [InlineData("shop.example", "", "https://shop.example.thief.example", false)]
    [InlineData("shop.example", "", "https://thief.example", false)]
    [InlineData("shop.example", "", "null", false)]
    [InlineData("shop.example:443", "", "https://shop.example", true)]
    [InlineData("localhost:5001", "", "http://localhost:5001", true)]
    [InlineData("localhost:5001", "", "http://localhost:3000", false)]
    [InlineData("[::1]:5001", "", "http://[::1]:5001", true)]
    [InlineData("app-7.internal", "", "https://shop.example", false)]
    [InlineData("", "", "https://shop.example", false)]
    public async Task TellsWhoSentPost(string host, string sender, string origin, bool passes)
    {
        using var app =
            new TestedApp(
                new Routes(new Closed(new RoleGivingCookieLogin()))
            );
        await app.StartAsync();

        Assert.Equal(
            passes ? StatusCodes.Status404NotFound : StatusCodes.Status403Forbidden,
            (
                await app.GetTestServer()
                    .SendAsync(request =>
                    {
                        request.Request.Method = "POST";
                        request.Request.Host = new HostString(host);
                        request.Request.Headers["Sec-Fetch-Site"] = sender;
                        request.Request.Headers.Origin = origin;
                    })
            ).Response.StatusCode
        );
    }

    [Theory]
    [InlineData("https://www.shop.example", true)]
    [InlineData("https://tea.example", true)]
    [InlineData("https://thief.example", false)]
    [InlineData("null", false)]
    [InlineData("", false)]
    public async Task LetsNamedWebsitesPass(string origin, bool passes)
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://WWW.shop.example/", "https://tea.example"),
                new Routes(new Closed(new RoleGivingCookieLogin()))
            );
        await app.StartAsync();

        Assert.Equal(
            passes ? StatusCodes.Status404NotFound : StatusCodes.Status403Forbidden,
            (
                await app.GetTestServer()
                    .SendAsync(request =>
                    {
                        request.Request.Method = "POST";
                        request.Request.Headers["Sec-Fetch-Site"] = "cross-site";
                        request.Request.Headers.Origin = origin;
                        request.Request.Headers.Cookie = "login=ada";
                    })
            ).Response.StatusCode
        );
    }

    [Theory]
    [InlineData("https://shop.example", "POST", "text/plain", "", "", true)]
    [InlineData("https://shop.example", "POST", "", "", "", true)]
    [InlineData("https://shop.example", "POST", "application/json", "", "Basic YWRhOnRlYQ==", true)]
    [InlineData("https://shop.example", "DELETE", "", "", "Basic YWRhOnRlYQ==", true)]
    [InlineData("https://shop.example", "POST", "", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("https://shop.example", "POST", "Text/Plain; charset=utf-8", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("https://shop.example", "POST", "multipart/form-data; boundary=tea", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("https://shop.example", "POST", "application/x-www-form-urlencoded", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("https://shop.example", "POST", "no media", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("https://shop.example", "POST", "text/plain", "login=ada", "", false)]
    [InlineData("https://shop.example", "POST", "application/json", "login=ada", "", false)]
    [InlineData("https://shop.example", "DELETE", "", "login=ada", "", false)]
    [InlineData("https://thief.example", "POST", "application/json", "", "", false)]
    [InlineData("null", "POST", "application/json", "", "", false)]
    public async Task LetsWebsiteWithoutCookiesPassWithoutLoginOfBrowser(
        string origin,
        string method,
        string contentType,
        string cookie,
        string authorization,
        bool passes
    )
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://shop.example")
                    .WithoutCookies(),
                new Routes(new Closed(new RoleGivingCookieLogin()))
            );
        await app.StartAsync();

        Assert.Equal(
            passes ? StatusCodes.Status404NotFound : StatusCodes.Status403Forbidden,
            (
                await app.GetTestServer()
                    .SendAsync(request =>
                    {
                        request.Request.Method = method;
                        request.Request.Headers.Origin = origin;
                        foreach (
                            var (name, value) in
                            new[] { ("Content-Type", contentType), ("Cookie", cookie), ("Authorization", authorization) }
                                .Where(header => header.Item2.Length > 0)
                        )
                            request.Request.Headers[name] = value;
                    })
            ).Response.StatusCode
        );
    }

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
