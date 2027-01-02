using System.Net;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.LoginKey;
using Xunit;

namespace AspDeck.Tests.OpenId;

public sealed class CallbackPathsTests
{
    [Theory]
    [InlineData("form_post", "post")]
    [InlineData("form_post", "both")]
    [InlineData("query", "get")]
    [InlineData("query", "both")]
    public async Task LeadUserThroughRouteGroups(string responseMode, string methods)
    {
        var login = new OpenIdLogin(new ShopSettings(), new ResponseModeFeature(responseMode));
        IRoute[] callbacks =
        [
            new Get("/back", new LoginCallbackAnswer(login)),
            new Post("/back/", new LoginCallbackAnswer(login))
        ];
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new RouteGroup(
                        "/team",
                        new RouteGroup(
                            "/enter",
                            [
                                new Get("/", new LoginAnswer(login)),
                                .. callbacks.Where((_, index) => methods == "both" || index == (methods == "post" ? 1 : 0))
                            ]
                        ),
                        new RouteGroup(
                            "/leave",
                            new Post("/", new LogoutAnswer(login)),
                            new Get("/back", new LogoutCallbackAnswer(login))
                        )
                    ),
                    new Get("/bye", () => "Bye"),
                    new Closed(login, new Get("/orders", () => "Green tea"))
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider);
        var loginAnswer = await browser.Answer("/team/enter?returnUrl=/orders");

        Assert.Equal(
            ("Green tea", "Bye"),
            (
                loginAnswer.Body,
                (
                    await browser.Answer(new HttpRequestMessage(HttpMethod.Post, "/team/leave?returnUrl=/bye"))
                ).Body
            )
        );
    }

    [Theory]
    [InlineData(0, "", "new Get(\"/login\", new LoginAnswer(login))")]
    [InlineData(1, "", "new Post(\"/login/callback\", new LoginCallbackAnswer(login))")]
    [InlineData(2, "", "new Post(\"/logout\", new LogoutAnswer(login))")]
    [InlineData(3, "", "new Get(\"/logout/callback\", new LogoutCallbackAnswer(login))")]
    [InlineData(1, "staff", "new Post(\"/staff/login/callback\", new LoginCallbackAnswer(login))")]
    public async Task ShowMissingRoute(int missing, string name, string line)
    {
        var login = new OpenIdLogin(name, new ShopSettings());
        IRoute[] routes =
        [
            new Get("/login", new LoginAnswer(login)),
            new Post("/login/callback", new LoginCallbackAnswer(login)),
            new Post("/logout", new LogoutAnswer(login)),
            new Get("/logout/callback", new LogoutCallbackAnswer(login)),
            new Closed(login)
        ];
        using var app =
            new TestedApp(
                new Routes([.. routes.Where((_, index) => index != missing)])
            );

        Assert.Contains(
            line,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("login again", "its LoginAnswer has several paths: /login, /enter")]
    [InlineData("callback again", "its LoginCallbackAnswer has several paths: /login/callback, /back")]
    [InlineData("logout by link", "its LogoutAnswer at /logout answers POST, GET instead of POST")]
    [InlineData("login by put", "its LoginCallbackAnswer at /login/callback answers POST, PUT instead of POST")]
    [InlineData("own page", "another route has the path /login/callback of its LoginCallbackAnswer")]
    public async Task RefuseSecondRoute(string second, string reason)
    {
        var login = new OpenIdLogin(new ShopSettings());
        using var app =
            new TestedApp(
                new Routes(
                    new ProviderRoutes(login),
                    second switch
                    {
                        "login again" => new Get("/enter", new LoginAnswer(login)),
                        "callback again" => new Get("/back", new LoginCallbackAnswer(login)),
                        "logout by link" => new Get("/logout", new LogoutAnswer(login)),
                        "login by put" => new Put("/login/callback", new LoginCallbackAnswer(login)),
                        _ => new Get("/Login/Callback/", () => "Our own page")
                    }
                )
            );

        Assert.Contains(
            reason,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefuseOnePathForBothCallbacks()
    {
        var login = new OpenIdLogin(new ShopSettings());
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/login", new LoginAnswer(login)),
                    new Post("/callback", new LoginCallbackAnswer(login)),
                    new Post("/logout", new LogoutAnswer(login)),
                    new Get("/callback", new LogoutCallbackAnswer(login)),
                    new Closed(login)
                )
            );

        Assert.Contains(
            "another route has the path /callback",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("query", "new Get(\"/login/callback\", new LoginCallbackAnswer(login))")]
    [InlineData("fragment", "The response mode \"fragment\"")]
    public async Task RefuseResponseThatNoRouteGets(string responseMode, string advice)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/", () => "The start page"),
                    new ProviderRoutes(new OpenIdLogin(new ShopSettings(), new ResponseModeFeature(responseMode)))
                )
            );

        Assert.Contains(
            advice,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/{shop}/login", "/logout", "/{shop}/login")]
    [InlineData("/login", "/{shop}/logout", "/{shop}/logout")]
    public async Task RefuseValueInPath(string loginPath, string logoutPath, string named)
    {
        using var app =
            new TestedApp(
                new Routes(new ProviderRoutes(new OpenIdLogin(new ShopSettings()), loginPath, logoutPath))
            );

        Assert.Contains(
            $"can't have the path {named}",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/team/login", "/team/logout")]
    [InlineData("/enter", "/leave")]
    public async Task KeepCookieOfMovedRoutes(string loginPath, string logoutPath)
    {
        var keys = new RamXmlRepository();
        var cookies = new CookieContainer();
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(new ProviderRoutes(new OpenIdLogin(new ShopSettings(), keys)))
            );
        using var movedApp =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new ProviderRoutes(
                        new OpenIdLogin(new ShopSettings(), keys),
                        loginPath,
                        logoutPath,
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        await movedApp.StartAsync();
        await new BrowserAnswers(app, provider, cookies)
            .Answer("/login");

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new BrowserAnswers(movedApp, provider, cookies)
                .Answer("/orders")
        );
    }
}
