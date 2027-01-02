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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class ReverseProxyTests
{
    [Theory]
    [InlineData("10.0.0.4", "10.0.0.4")]
    [InlineData("10.0.0.0/24", "10.0.0.4")]
    [InlineData("10.0.0.4", "::ffff:10.0.0.4")]
    [InlineData("fd00::4", "fd00::4")]
    [InlineData("fd00::/64", "fd00::4")]
    public async Task TakesAddressFromNamedProxy(string proxy, string sender)
    {
        Assert.Equal(
            "https://shop.example 203.0.113.7",
            (
                await new HostAnswers(new AddressTellingApp(sender, new ReverseProxy(proxy)))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers =
                            {
                                { "X-Forwarded-Proto", "https" },
                                { "X-Forwarded-Host", "shop.example" },
                                { "X-Forwarded-For", "203.0.113.7" }
                            }
                        }
                    )
            ).Body
        );
    }

    [Theory]
    [InlineData("10.0.0.5")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("")]
    public async Task IgnoresHeadersOfOtherSender(string sender)
    {
        Assert.Equal(
            $"http://127.0.0.1:5001 {sender}",
            (
                await new HostAnswers(new AddressTellingApp(sender, new ReverseProxy("10.0.0.4")))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers =
                            {
                                { "X-Forwarded-Proto", "https" },
                                { "X-Forwarded-Host", "shop.example" },
                                { "X-Forwarded-For", "203.0.113.7" }
                            }
                        }
                    )
            ).Body
        );
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("198.51.100.1, 203.0.113.7", "203.0.113.7")]
    [InlineData("203.0.113.7, 10.0.1.9", "203.0.113.7")]
    [InlineData("198.51.100.1, 203.0.113.7, 10.0.1.9", "203.0.113.7")]
    [InlineData("10.0.1.9, 203.0.113.7", "203.0.113.7")]
    [InlineData("203.0.113.7:50123", "203.0.113.7")]
    [InlineData("green tea", "10.0.0.4")]
    public async Task FindsVisitorAheadOfNamedProxies(string forwardedFor, string visitor)
    {
        Assert.Equal(
            $"http://127.0.0.1:5001 {visitor}",
            (
                await new HostAnswers(new AddressTellingApp("10.0.0.4", new ReverseProxy("10.0.0.4", "10.0.1.0/24")))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers = { { "X-Forwarded-For", forwardedFor } }
                        }
                    )
            ).Body
        );
    }

    [Theory]
    [InlineData("https, http")]
    [InlineData("https")]
    public async Task TakesProtocolOfVisitorFromChain(string forwardedProto)
    {
        Assert.Equal(
            "https://127.0.0.1:5001 203.0.113.7",
            (
                await new HostAnswers(new AddressTellingApp("10.0.0.4", new ReverseProxy("10.0.0.4", "10.0.1.0/24")))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers =
                            {
                                { "X-Forwarded-For", "203.0.113.7, 10.0.1.9" },
                                { "X-Forwarded-Proto", forwardedProto }
                            }
                        }
                    )
            ).Body
        );
    }

    [Theory]
    [InlineData("shop.example", "shop.example")]
    [InlineData("SHOP.example:8443", "SHOP.example:8443")]
    [InlineData("tea.shop.example", "tea.shop.example")]
    [InlineData("thief.example", "localhost:5001")]
    [InlineData("shop.example.thief.example", "localhost:5001")]
    public async Task IgnoresForeignHost(string forwardedHost, string host)
    {
        Assert.Equal(
            $"http://{host} 10.0.0.4",
            (
                await new HostAnswers(
                    new AddressTellingApp(
                        "10.0.0.4",
                        new ReverseProxy("10.0.0.4"),
                        new AsIngredient(builder =>
                            builder.Configuration["AllowedHosts"] = "shop.example;*.shop.example;localhost"
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Get, "http://localhost:5001/")
                    {
                        Headers = { { "X-Forwarded-Host", forwardedHost } }
                    }
                )
            ).Body
        );
    }

    [Fact]
    public async Task IgnoresOtherSenderBesideSettingOfAspNet()
    {
        Assert.Equal(
            "http://127.0.0.1:5001 10.0.0.5",
            (
                await new HostAnswers(
                    new AddressTellingApp(
                        "10.0.0.5",
                        new ReverseProxy("10.0.0.4"),
                        new AsIngredient(builder => builder.Configuration["FORWARDEDHEADERS_ENABLED"] = "true")
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                    {
                        Headers = { { "X-Forwarded-Proto", "https" } }
                    }
                )
            ).Body
        );
    }

    [Theory]
    [InlineData("true", 1)]
    [InlineData("TRUE", 1)]
    [InlineData("false", 0)]
    [InlineData("", 0)]
    public async Task WarnsOnceOfSettingItSwitchesOff(string setting, int warnings)
    {
        var messages = new ConcurrentQueue<string>();
        using (
            var app =
                new TestedApp(
                    new ReverseProxy("10.0.0.4"),
                    new AsIngredient(builder => builder.Configuration["FORWARDEDHEADERS_ENABLED"] = setting),
                    new Log(new ProviderTarget(() => new BufferingLoggerProvider(messages)))
                )
        )
            await app.StartAsync();

        Assert.Equal(
            warnings,
            messages.Count(message =>
                message.StartsWith("Warning") && message.Contains("ASPNETCORE_FORWARDEDHEADERS_ENABLED")
            )
        );
    }

    [Fact]
    public async Task ComesBackFromLoginInEveryOrder()
    {
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new ReverseProxy("10.0.0.4"),
                new Https(),
                new AllowedRequests(_ => false),
                new Routes(
                    new ProviderRoutes(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", (HttpRequest request) =>
                            $"{request.Scheme}://{request.Host} {request.HttpContext.Connection.RemoteIpAddress}"
                        )
                    )
                )
            )
        )
        {
            using var app = new ProviderAskingApp(provider, [new ProxiedRequests(), .. ingredients]);
            await app.StartAsync();
            answers.Add(
                await new BrowserAnswers(app, provider)
                    .Answer("/login?returnUrl=/orders")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(
                new Answer(HttpStatusCode.OK, "https://shop.example 203.0.113.7"),
                PERMUTATIONS_OF_FOUR
            ),
            answers
        );
    }

    [Fact]
    public async Task KeepsLoginCookieToHttps()
    {
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();
        using var app =
            new ProviderAskingApp(
                provider,
                new ProxiedRequests(),
                new ReverseProxy("10.0.0.4"),
                new Routes(
                    new Get("/", () => "The start page"),
                    new ProviderRoutes(new OpenIdLogin(new ShopSettings()))
                )
            );
        await app.StartAsync();
        var cookies = new CookieContainer();
        await new BrowserAnswers(app, provider, cookies)
            .Answer("/login");

        Assert.Equal(
            [true],
            cookies
                .GetCookies(new Uri("https://shop.example"))
                .Select(cookie => cookie.Secure)
        );
    }

    [Theory]
    [InlineData("https://shop.example", HttpStatusCode.OK)]
    [InlineData("https://thief.example", HttpStatusCode.Forbidden)]
    [InlineData("http://127.0.0.1:5001", HttpStatusCode.Forbidden)]
    public async Task ComparesOriginWithHostOfVisitor(string origin, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new ProxiedRequests(),
                        new ReverseProxy("10.0.0.4"),
                        new AllowedRequests(_ => false),
                        new Routes(new Post("/orders", () => "Saved"))
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "https://shop.example/orders")
                    {
                        Headers = { { "Origin", origin } }
                    }
                )
            ).Status
        );
    }

    [Fact]
    public async Task LeadsVisitorOverHttpToHttps()
    {
        using var app =
            new TestedApp(
                new Https(),
                new ReverseProxy("10.0.0.4"),
                new ProxiedRequests()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("http://shop.example/orders");

        Assert.Equal("https://shop.example/orders", $"{response.Headers.Location}");
    }

    [Theory]
    [InlineData("shop.example")]
    [InlineData("10.0.0.4:5001")]
    [InlineData("10.0.0.0/33")]
    [InlineData("")]
    public async Task RefusesUnreadableName(string proxy)
    {
        using var app = new TestedApp(new ReverseProxy("10.0.0.4", proxy));

        Assert.Contains(
            $"\"{proxy}\"",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesToNameNoProxy()
    {
        using var app = new TestedApp(new ReverseProxy());

        Assert.Contains(
            "names no proxy",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesSecondOne()
    {
        using var app = new TestedApp(new ReverseProxy("10.0.0.4"), new UncheckedReverseProxy());

        Assert.Contains(
            "ReverseProxy, UncheckedReverseProxy",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
