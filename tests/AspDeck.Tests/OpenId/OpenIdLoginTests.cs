using System.Collections.Concurrent;
using System.Net;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.OpenId;

public sealed class OpenIdLoginTests
{
    [Theory]
    [InlineData("/login?returnUrl=/orders", "ada ada@shop.example")]
    [InlineData("/login", "The start page")]
    [InlineData("/login?returnUrl=", "The start page")]
    [InlineData("/login?returnUrl=https://thief.example/orders", "The start page")]
    [InlineData("/login?returnUrl=~/orders", "The start page")]
    [InlineData("/login?returnUrl=//thief.example/orders", "The start page")]
    [InlineData("/login?returnUrl=/%5Cthief.example/orders", "The start page")]
    public async Task ComesBackToPageOfApp(string path, string body)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Get("/", () => "The start page"),
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", (User user) => $"{user.Name} {user.Email}")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, body),
            await new BrowserAnswers(app, provider)
                .Answer(path)
        );
    }

    [Theory]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/orders/text", HttpStatusCode.Unauthorized)]
    [InlineData("/settings", HttpStatusCode.Unauthorized)]
    [InlineData("/authorized", HttpStatusCode.Unauthorized)]
    [InlineData("/login/callback", HttpStatusCode.Unauthorized)]
    [InlineData("/login/callback?error=access_denied", HttpStatusCode.Unauthorized)]
    [InlineData("/login", HttpStatusCode.Redirect)]
    public async Task AnswersCallerWithoutLogin(string path, HttpStatusCode status)
    {
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();

        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new ProviderAskingApp(
                        provider,
                        new AsIngredient(builder =>
                            builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy)
                        ),
                        new Routes(
                            new Closed(
                                new OpenIdLogin(new ShopSettings()),
                                new Get("/orders", () => new Answer(HttpStatusCode.OK, "Green tea")),
                                new Get("/orders/text", () => "Green tea"),
                                new Get("/authorized", [Authorize] () => "Green tea"),
                                new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                            )
                        )
                    )
                ).Answer(path)
            ).Status
        );
    }

    [Theory]
    [InlineData("/signin-oidc")]
    [InlineData("/signout-oidc")]
    [InlineData("/signout-callback-oidc")]
    public async Task AddsNoPathOfItsOwnChoice(string path) =>
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(new OpenIdLogin(new ShopSettings()))
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("/login", "/orders", HttpStatusCode.OK)]
    [InlineData("/login", "/staff", HttpStatusCode.Unauthorized)]
    [InlineData("/staff/login", "/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/staff/login", "/staff", HttpStatusCode.OK)]
    public async Task OpensOwnRoutesAlone(string loginPath, string path, HttpStatusCode status)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea")
                    ),
                    new Closed(
                        new OpenIdLogin("/staff/login", new ShopSettings()),
                        new Get("/staff", () => "All orders")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        await browser.Answer(loginPath);

        Assert.Equal(
            status,
            (await browser.Answer(path)).Status
        );
    }

    [Fact]
    public async Task RefusesCookieUnderNameOfOtherLogin()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings())),
                    new Closed(
                        new OpenIdLogin("/staff/login", new ShopSettings()),
                        new Get("/staff", () => "All orders")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var customerCookies = new CookieContainer();
        await new BrowserAnswers(app, provider, customerCookies)
            .Answer("/login");
        var staffCookies = new CookieContainer();
        await new BrowserAnswers(app, provider, staffCookies)
            .Answer("/staff/login");
        var shop = new Uri("https://shop.example");
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(
            "Cookie",
            $"{staffCookies.GetCookies(shop).Single().Name}={customerCookies.GetCookies(shop).Single().Value}"
        );
        using var response = await client.GetAsync("/staff");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OpensNoRouteByCookieWithCopiedUser()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication("Copy")
                        .AddCookie("Copy")
                ),
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/copy", (HttpContext request) =>
                            Results.SignIn(request.User, authenticationScheme: "Copy")
                        ),
                        new Get("/orders", [Authorize(AuthenticationSchemes = "Copy")] () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var cookies = new CookieContainer();
        await new BrowserAnswers(app, provider, cookies)
            .Answer("/login?returnUrl=/copy");
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add(
            "Cookie",
            cookies
                .GetCookies(new Uri("https://shop.example"))
                .Where(cookie => cookie.Name.EndsWith("Copy"))
                .Select(cookie => $"{cookie}")
        );
        using var response = await client.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/drafts", HttpStatusCode.OK)]
    [InlineData("/attribute", HttpStatusCode.OK)]
    [InlineData("/settings", HttpStatusCode.Forbidden)]
    public async Task BringsRolesOfProvider(string path, HttpStatusCode status)
    {
        using var provider = new ProviderApp("ada", "reader", "editor");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Open(new RoleAccess("editor"), new Get("/drafts", () => "Green tea")),
                        new Get("/attribute", [Authorize(Roles = "editor")] () => "Green tea"),
                        new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            status,
            (
                await new BrowserAnswers(app, provider)
                    .Answer($"/login?returnUrl={path}")
            ).Status
        );
    }

    [Fact]
    public async Task KeepsRolesOfProviderBesideThoseOfApp()
    {
        var roles = new Dictionary<string, string[]> { ["ada"] = ["admin"] };
        using var provider = new ProviderApp("ada", "editor");
        using var app =
            new ProviderAskingApp(
                provider,
                new Roles(user => roles[user.Name]),
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Open(new RoleAccess("editor"), new Get("/drafts", () => "Green tea")),
                        new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        var before = await browser.Answer("/login?returnUrl=/settings");
        roles["ada"] = [];
        var after = await browser.Answer("/settings");

        Assert.Equal(
            (HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.OK),
            (
                before.Status,
                after.Status,
                (await browser.Answer("/drafts")).Status
            )
        );
    }

    [Fact]
    public async Task AnswersUnauthorizedToRefusedLogin()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings("black tea")),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new BrowserAnswers(app, provider)
                    .Answer("/login?returnUrl=/orders")
            ).Status
        );
    }

    [Theory]
    [InlineData("black tea")]
    [InlineData("green tea")]
    public async Task LogsNoSecret(string secret)
    {
        var lines = new ConcurrentQueue<string>();
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new AsIngredient(builder => builder.Logging.SetMinimumLevel(LogLevel.Trace)),
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(lines)
                        )
                    )
                ),
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings(secret)),
                        new Get("/orders", () => "Fennel")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        await new BrowserAnswers(app, provider)
            .Answer("/login?returnUrl=/orders");

        Assert.DoesNotContain(
            lines,
            line => line.Contains(secret[..5], StringComparison.OrdinalIgnoreCase) || line.Contains("callback?")
        );
    }

    [Theory]
    [InlineData("", "shop", "green tea", "The setting \"Authority\" of the OpenIdLogin is empty.")]
    [InlineData("https://provider.example", "", "green tea", "The setting \"ClientId\" of the OpenIdLogin is empty.")]
    [InlineData("https://provider.example", "shop", "", "The setting \"Secret\" of the OpenIdLogin is empty.")]
    [InlineData("provider", "shop", "green tea", "The setting \"Authority\" of the OpenIdLogin is no address with https.")]
    [InlineData(
        "http://provider.example",
        "shop",
        "green tea",
        "The setting \"Authority\" of the OpenIdLogin is no address with https."
    )]
    public async Task RefusesUnusableSettingBeforeStart(string authority, string clientId, string secret, string message)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new OpenIdLogin(
                            new GivenSettings(("Authority", authority), ("ClientId", clientId), ("Secret", secret))
                        )
                    )
                )
            );

        Assert.Equal(
            message,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("Authority")]
    [InlineData("ClientId")]
    [InlineData("Secret")]
    public async Task RefusesMissingSettingBeforeStart(string missingName)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new OpenIdLogin(
                            new GivenSettings(
                                new[]
                                {
                                    ("Authority", "https://provider.example"),
                                    ("ClientId", "shop"),
                                    ("Secret", "green tea")
                                }.Where(setting => setting.Item1 != missingName)
                                    .ToArray()
                            )
                        )
                    )
                )
            );

        Assert.Contains(
            $"\"{missingName}\" is missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/login", "/login", "/login")]
    [InlineData("/login", "/Login", "/login")]
    [InlineData("/login", "/login/", "/login")]
    [InlineData("staff/login", "/login", "staff/login")]
    [InlineData("/{shop}/login", "/login", "/{shop}/login")]
    public async Task RefusesUnusableLoginPathBeforeStart(string firstPath, string secondPath, string namedPath)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(new OpenIdLogin(firstPath, new ShopSettings())),
                    new Closed(new OpenIdLogin(secondPath, new ShopSettings()))
                )
            );

        Assert.Contains(
            namedPath,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("", "/login")]
    [InlineData("", "/Login/")]
    [InlineData("", "login")]
    [InlineData("/staff", "/login")]
    public async Task RefusesRouteWithPathOfLoginBeforeStart(string group, string path)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(group, new Get(path, () => "Our own page")),
                    new Closed(new OpenIdLogin($"{group}/login", new ShopSettings()))
                )
            );

        Assert.Contains(
            $"GET {group}/login",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("a Post")]
    [InlineData("a value in the path")]
    [InlineData("another host")]
    public async Task StartsWithRouteThatLeavesLoginItsRequests(string other)
    {
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();

        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new HostAnswers(
                    new ProviderAskingApp(
                        provider,
                        new Routes(
                            other switch
                            {
                                "a Post" => new Post("/login", () => "Posted"),
                                "a value in the path" => new Get("/{page}", (string page) => page),
                                _ =>
                                    new AsRoute(
                                        _ => { },
                                        endpoints =>
                                            endpoints
                                                .MapGet("/login", () => "Our own page")
                                                .RequireHost("admin.example")
                                    )
                            },
                            new Closed(new OpenIdLogin(new ShopSettings()))
                        )
                    )
                ).Answer("/login")
            ).Status
        );
    }

    [Fact]
    public async Task LeavesItsRoutesToTestLogin() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ada"),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ada"),
                    new Routes(
                        new Closed(
                            new OpenIdLogin(new ShopSettings()),
                            new Get("/me", (User user) => user.Name)
                        )
                    )
                )
            ).Answer("/me")
        );

    [Fact]
    public async Task AsksProviderOnSameMachineWithoutHttps()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new OpenIdLogin(
                            new GivenSettings(
                                ("Authority", "http://localhost:8080/realms/shop"),
                                ("ClientId", "shop"),
                                ("Secret", "green tea")
                            )
                        ),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
