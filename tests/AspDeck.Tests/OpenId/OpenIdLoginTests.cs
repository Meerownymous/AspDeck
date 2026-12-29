using System.Collections.Concurrent;
using System.Net;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Key;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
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

    [Theory]
    [InlineData("/login", "/logout", "The start page")]
    [InlineData("/login", "/logout?returnUrl=/bye", "Bye")]
    [InlineData("/login", "/logout?returnUrl=https://thief.example/bye", "The start page")]
    [InlineData("/staff/login", "/staff/logout", "The start page")]
    [InlineData("/staff/enter", "/staff/enter/logout", "The start page")]
    public async Task ComesBackToPageOfAppAfterLogout(string loginPath, string logoutPath, string body)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Get("/", () => "The start page"),
                    new Get("/bye", () => "Bye"),
                    new Closed(new OpenIdLogin(loginPath, new ShopSettings()))
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        await browser.Answer(loginPath);

        Assert.Equal(
            new Answer(HttpStatusCode.OK, body),
            await browser.Answer(
                new HttpRequestMessage(HttpMethod.Post, logoutPath)
            )
        );
    }

    [Theory]
    [InlineData("/logout", HttpStatusCode.Unauthorized, HttpStatusCode.OK)]
    [InlineData("/staff/logout", HttpStatusCode.OK, HttpStatusCode.Unauthorized)]
    public async Task EndsOwnLoginAlone(string logoutPath, HttpStatusCode orders, HttpStatusCode staff)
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
        await browser.Answer("/login");
        await browser.Answer("/staff/login");
        await browser.Answer(
            new HttpRequestMessage(HttpMethod.Post, logoutPath)
        );
        var ordersAnswer = await browser.Answer("/orders");

        Assert.Equal(
            (orders, staff),
            (
                ordersAnswer.Status,
                (await browser.Answer("/staff")).Status
            )
        );
    }

    [Fact]
    public async Task EndsSessionOfProvider()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings()))
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var cookies = new CookieContainer();
        var browser = new BrowserAnswers(app, provider, cookies);
        await browser.Answer("/login");
        await browser.Answer(
            new HttpRequestMessage(HttpMethod.Post, "/logout")
        );

        Assert.Empty(
            cookies.GetCookies(new Uri("https://provider.example"))
        );
    }

    [Fact]
    public async Task KeepsCookieFromPostsOfOtherWebsites()
    {
        var setCookies = new ConcurrentQueue<string>();
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new AsIngredient(
                    Place.BeforeFiles,
                    webApp =>
                        webApp.Use(async (request, next) =>
                            {
                                await next(request);
                                foreach (var cookie in request.Response.Headers.SetCookie)
                                    setCookies.Enqueue($"{cookie}");
                            }
                        )
                ),
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings()))
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        await new BrowserAnswers(app, provider)
            .Answer("/login");

        Assert.Contains(
            "samesite=lax",
            setCookies.Last(cookie => cookie.Contains("expires=Thu, 01 Jan 1970") is false)
        );
    }

    [Fact]
    public async Task RemovesNoCookieAtLogoutWithoutLogin()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings()))
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PostAsync("/logout", new StringContent(""));

        Assert.Equal(
            (HttpStatusCode.Redirect, "/", false),
            (
                response.StatusCode,
                $"{response.Headers.Location}",
                response.Headers.Contains("Set-Cookie")
            )
        );
    }

    [Theory]
    [InlineData("same-site", HttpStatusCode.OK)]
    [InlineData("cross-site", HttpStatusCode.OK)]
    [InlineData("same-origin", HttpStatusCode.Unauthorized)]
    public async Task KeepsLoginAtLogoutOfOtherWebsite(string sender, HttpStatusCode status)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        await browser.Answer("/login");
        await browser.Answer(
            new HttpRequestMessage(HttpMethod.Post, "/logout") { Headers = { { "Sec-Fetch-Site", sender } } }
        );

        Assert.Equal(
            status,
            (await browser.Answer("/orders")).Status
        );
    }

    [Theory]
    [InlineData("/logout")]
    [InlineData("/logout/callback")]
    [InlineData("/signout-oidc?iss=https://provider.example")]
    public async Task KeepsLoginAtLink(string path)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        await browser.Answer("/login");
        await browser.Answer(path);

        Assert.Equal(
            HttpStatusCode.OK,
            (await browser.Answer("/orders")).Status
        );
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task EndsLoginIfProviderCannotEndItsSession(HttpStatusCode providerStatus)
    {
        var keys = new EphemeralDataProtectionProvider();
        var sharedKeys =
            new AsIngredient(builder => builder.Services.AddSingleton<IDataProtectionProvider>(keys));
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                sharedKeys,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings()))
                )
            );
        using var otherProvider =
            new TestedApp(
                new Routes(
                    new Get("/.well-known/openid-configuration", () =>
                        Results.Json(new { issuer = "https://provider.example" }, statusCode: (int)providerStatus)
                    )
                )
            );
        using var restartedApp =
            new ProviderAskingApp(
                otherProvider,
                sharedKeys,
                new Routes(
                    new Get("/", () => "The start page"),
                    new Closed(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        await otherProvider.StartAsync();
        await restartedApp.StartAsync();
        var cookies = new CookieContainer();
        await new BrowserAnswers(app, provider, cookies)
            .Answer("/login");
        var browser = new BrowserAnswers(restartedApp, otherProvider, cookies);
        var before = await browser.Answer("/orders");
        var logout =
            await browser.Answer(
                new HttpRequestMessage(HttpMethod.Post, "/logout")
            );

        Assert.Equal(
            (HttpStatusCode.OK, new Answer(HttpStatusCode.OK, "The start page"), HttpStatusCode.Unauthorized),
            (
                before.Status,
                logout,
                (await browser.Answer("/orders")).Status
            )
        );
    }

    [Fact]
    public async Task EncodesPageAfterLogout()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings()))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PostAsync("/logout?returnUrl=/caf%C3%A9/a%2520b", new StringContent(""));

        Assert.Equal(
            "/caf%C3%A9/a%20b",
            response.Headers
                .GetValues("Location")
                .Single()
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
    [InlineData("shop", HttpStatusCode.OK)]
    [InlineData("office", HttpStatusCode.Unauthorized)]
    public async Task AnswersCookieOfAppWithSameKeys(string secondClient, HttpStatusCode status)
    {
        var keys = new RamKeys();
        var cookies = new CookieContainer();
        using var provider = new ProviderApp("ada");
        using var firstApp =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings(), keys))
                )
            );
        using var secondApp =
            new ProviderAskingApp(
                provider,
                new AsIngredient(builder =>
                    builder.Services
                        .AddDataProtection()
                        .UseEphemeralDataProtectionProvider()
                ),
                new Routes(
                    new Closed(
                        new OpenIdLogin(
                            new GivenSettings(
                                ("Authority", "https://provider.example"),
                                ("ClientId", secondClient),
                                ("Secret", "green tea")
                            ),
                            keys
                        ),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await firstApp.StartAsync();
        await secondApp.StartAsync();
        await new BrowserAnswers(firstApp, provider, cookies)
            .Answer("/login");

        Assert.Equal(
            status,
            (
                await new BrowserAnswers(secondApp, provider, cookies)
                    .Answer("/orders")
            ).Status
        );
    }

    [Fact]
    public async Task RefusesCookieOfAppWithOtherKeys()
    {
        var cookies = new CookieContainer();
        using var provider = new ProviderApp("ada");
        using var firstApp =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings(), new RamKeys()))
                )
            );
        using var secondApp =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings(), new RamKeys()),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await firstApp.StartAsync();
        await secondApp.StartAsync();
        await new BrowserAnswers(firstApp, provider, cookies)
            .Answer("/login");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new BrowserAnswers(secondApp, provider, cookies)
                    .Answer("/orders")
            ).Status
        );
    }

    [Fact]
    public async Task FinishesLoginThatFirstAppBegan()
    {
        var keys = new RamKeys();
        var cookies = new CookieContainer();
        using var provider = new ProviderApp("ada");
        using var firstApp =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings(), keys))
                )
            );
        using var secondApp =
            new ProviderAskingApp(
                provider,
                new AsIngredient(builder =>
                    builder.Services
                        .AddDataProtection()
                        .UseEphemeralDataProtectionProvider()
                ),
                new Routes(
                    new Closed(
                        new OpenIdLogin(new ShopSettings(), keys),
                        new Get("/orders", (User user) => user.Name)
                    )
                )
            );
        await provider.StartAsync();
        await firstApp.StartAsync();
        await secondApp.StartAsync();
        using var client = firstApp.GetTestClient();
        client.BaseAddress = new Uri("https://shop.example");
        using var response = await client.GetAsync("/login?returnUrl=/orders");
        foreach (var cookie in response.Headers.GetValues("Set-Cookie"))
            cookies.SetCookies(new Uri("https://shop.example/login/callback"), cookie);

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ada"),
            await new BrowserAnswers(secondApp, provider, cookies)
                .Answer($"{response.Headers.Location}")
        );
    }

    [Fact]
    public async Task MakesKeyOfEachLoginAtStart()
    {
        var customerKeys = new RamKeys();
        var staffKeys = new RamKeys();
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings(), customerKeys)),
                    new Closed(new OpenIdLogin("/staff/login", new ShopSettings(), staffKeys))
                )
            );
        await app.StartAsync();
        var allCustomerKeys = await customerKeys.All();

        Assert.Equal(
            (1, 1),
            (allCustomerKeys.Length, (await staffKeys.All()).Length)
        );
    }

    [Fact]
    public async Task LogsWhyKeysCannotBeReadAtStart()
    {
        var lines = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(lines)
                        )
                    )
                ),
                new Routes(
                    new Closed(new OpenIdLogin(new ShopSettings(), new UnreachableKeys()))
                )
            );
        await app.StartAsync();

        Assert.Contains(
            lines,
            line => line.StartsWith("Error") && line.Contains("The database of the keys is away.")
        );
    }

    [Theory]
    [InlineData("/products", HttpStatusCode.OK)]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/login", HttpStatusCode.InternalServerError)]
    public async Task AnswersWithoutReadableKeys(string path, HttpStatusCode status)
    {
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", $".AspNetCore.OpenIdLogin%20%2Flogin=CfDJ8{new string('A', 60)}");

        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new ProviderAskingApp(
                        provider,
                        new Routes(
                            new Get("/products", () => "Green tea"),
                            new Closed(
                                new OpenIdLogin(new ShopSettings(), new UnreachableKeys()),
                                new Get("/orders", () => "Two green teas")
                            )
                        )
                    )
                ).Answer(request)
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
