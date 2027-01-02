using System.Collections.Concurrent;
using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.OpenId;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Login;

public sealed class JoinedLoginTests
{
    [Theory]
    [InlineData("ada", "green tea", HttpStatusCode.OK, "ada")]
    [InlineData("bob", "black tea", HttpStatusCode.OK, "bob")]
    [InlineData("ada", "black tea", HttpStatusCode.Unauthorized, "")]
    [InlineData("bob", "green tea", HttpStatusCode.Unauthorized, "")]
    [InlineData("ada", "", HttpStatusCode.Unauthorized, "")]
    [InlineData("cem", "white tea", HttpStatusCode.Unauthorized, "")]
    public async Task LetsInClientOfEachLogin(string clientId, string secret, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new CredentialsSendingAnswers(
                clientId,
                secret,
                new TestedApp(
                    new Routes(
                        new Closed(
                            new JoinedLogin(
                                new GivenClientLogin("ada", "green tea"),
                                new GivenClientLogin("bob", "black tea")
                            ),
                            new Get("/me", (User user) => user.Name)
                        ),
                        new Closed(
                            new GivenClientLogin("cem", "white tea"),
                            new Get("/admin", () => "All orders")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );

    [Fact]
    public async Task AsksStrangerOnceForBasicAuthentication()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new JoinedLogin(
                            new GivenClientLogin("ada", "green tea"),
                            new GivenClientLogin("bob", "black tea")
                        ),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.Equal(
            "401 Basic realm=\"Login\", charset=\"UTF-8\"",
            $"{(int)response.StatusCode} {string.Join(" | ", response.Headers.GetValues("WWW-Authenticate"))}"
        );
    }

    [Theory]
    [InlineData("ada", "green tea", 0)]
    [InlineData("bob", "black tea", 0)]
    [InlineData("ada", "black tea", 2)]
    [InlineData("cem", "white tea", 2)]
    public async Task LogsWrongCredentialsAlone(string clientId, string secret, int failures)
    {
        var notes = new ConcurrentQueue<string>();
        await new CredentialsSendingAnswers(
            clientId,
            secret,
            new NotingApp(
                notes,
                new Routes(
                    new Closed(
                        new JoinedLogin(
                            new GivenClientLogin("ada", "green tea"),
                            new GivenClientLogin("bob", "black tea")
                        ),
                        new Get("/orders", () => "Green tea")
                    ),
                    new Closed(
                        new GivenClientLogin("cem", "white tea"),
                        new Get("/admin", () => "All orders")
                    )
                )
            )
        ).Answer(new HttpRequestMessage(HttpMethod.Get, "/orders"));

        Assert.Equal(
            failures,
            notes.Count(note => note.Contains("Failure message: The client id or the secret is wrong."))
        );
    }

    [Theory]
    [InlineData("/orders", "ada", "green tea", HttpStatusCode.OK)]
    [InlineData("/orders", "bob", "black tea", HttpStatusCode.OK)]
    [InlineData("/admin", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", "bob", "black tea", HttpStatusCode.OK)]
    [InlineData("/reports", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/reports", "bob", "black tea", HttpStatusCode.OK)]
    [InlineData("/reports", "cem", "white tea", HttpStatusCode.OK)]
    public async Task SharesLoginWithOtherClosed(string path, string clientId, string secret, HttpStatusCode status)
    {
        var admin = new GivenClientLogin("bob", "black tea");

        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new JoinedLogin(
                                    new GivenClientLogin("ada", "green tea"),
                                    admin
                                ),
                                new Get("/orders", () => "Green tea")
                            ),
                            new Closed(admin, new Get("/admin", () => "All orders")),
                            new Closed(
                                new JoinedLogin(
                                    admin,
                                    new GivenClientLogin("cem", "white tea")
                                ),
                                new Get("/reports", () => "All orders")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );
    }

    [Theory]
    [InlineData("ada", "green tea", HttpStatusCode.OK)]
    [InlineData("bob", "black tea", HttpStatusCode.OK)]
    [InlineData("ada", "black tea", HttpStatusCode.Unauthorized)]
    public async Task TakesRepeatedAndNestedLogins(string clientId, string secret, HttpStatusCode status)
    {
        var login = new GivenClientLogin("ada", "green tea");
        var providerLogin = new OpenIdLogin(new ShopSettings());

        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new JoinedLogin(
                                    login,
                                    login,
                                    new JoinedLogin(
                                        login,
                                        new GivenClientLogin("bob", "black tea")
                                    )
                                ),
                                new Get("/orders", () => "Green tea")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/orders"))
            ).Status
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefusesMissingLoginBeforeStart(bool nested)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        nested
                            ? new JoinedLogin(
                                new GivenClientLogin("ada", "green tea"),
                                new JoinedLogin()
                            )
                            : new JoinedLogin(),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );

        Assert.Equal(
            "A JoinedLogin has no login, so it lets nobody in. Give it one.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("ada", "green tea", HttpStatusCode.Forbidden)]
    [InlineData("bob", "black tea", HttpStatusCode.OK)]
    [InlineData("bob", "green tea", HttpStatusCode.Unauthorized)]
    public async Task GivesEachUserTheirRoles(string clientId, string secret, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new Roles(user => user.Name == "bob" ? ["admin"] : []),
                        new Routes(
                            new Closed(
                                new JoinedLogin(
                                    new GivenClientLogin("ada", "green tea"),
                                    new GivenClientLogin("bob", "black tea")
                                ),
                                new Open(
                                    new RoleAccess("admin"),
                                    new Get("/settings", () => "dark")
                                )
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/settings"))
            ).Status
        );

    [Theory]
    [InlineData("/unknown", "", "", HttpStatusCode.Unauthorized, "")]
    [InlineData("/unknown", "bob", "green tea", HttpStatusCode.Unauthorized, "")]
    [InlineData("/unknown", "bob", "black tea", HttpStatusCode.OK, "bob")]
    [InlineData("/login", "", "", HttpStatusCode.OK, "ada")]
    [InlineData("/login", "bob", "green tea", HttpStatusCode.OK, "ada")]
    [InlineData("/login", "bob", "black tea", HttpStatusCode.OK, "bob")]
    public async Task LetsInPersonOfProviderBesideClient(
        string loginPath,
        string clientId,
        string secret,
        HttpStatusCode status,
        string body
    )
    {
        using var provider = new ProviderApp("ada");
        var login = new OpenIdLogin(new ShopSettings());
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new ProviderPages(login),
                    new Closed(
                        new JoinedLogin(
                            login,
                            new GivenClientLogin("bob", "black tea")
                        ),
                        new Get("/me", (User user) => user.Name)
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider, new CookieContainer());
        await browser.Answer(loginPath);

        Assert.Equal(
            new Answer(status, body),
            await new CredentialsSendingAnswers(clientId, secret, browser)
                .Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );
    }

    [Theory]
    [InlineData(true, "bob")]
    [InlineData(false, "ada")]
    public async Task TakesUserOfLastLoginWithRolesOfEach(bool clientIsLast, string userName)
    {
        using var provider = new ProviderApp("ada", "admin");
        var providerLogin = new OpenIdLogin(new ShopSettings());
        ILogin[] logins = [providerLogin, new GivenClientLogin("bob", "black tea")];
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    new ProviderPages(providerLogin),
                    new Closed(
                        new JoinedLogin(
                            clientIsLast ? logins : [.. logins.Reverse()]
                        ),
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/me", (User user) => user.Name)
                        )
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        var browser = new BrowserAnswers(app, provider, new CookieContainer());
        await browser.Answer("/login");

        Assert.Equal(
            new Answer(HttpStatusCode.OK, userName),
            await new CredentialsSendingAnswers("bob", "black tea", browser)
                .Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );
    }

    [Fact]
    public async Task LeavesItsRoutesToTestLogin() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "cem"),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("cem"),
                    new Routes(
                        new Closed(
                            new JoinedLogin(
                                new GivenClientLogin("ada", "green tea"),
                                new GivenClientLogin("bob", "black tea")
                            ),
                            new Get("/me", (User user) => user.Name)
                        )
                    )
                )
            ).Answer("/me")
        );

    [Theory]
    [InlineData("same-origin", HttpStatusCode.OK)]
    [InlineData("cross-site", HttpStatusCode.Forbidden)]
    public async Task RefusesChangeOfOtherWebsite(string sender, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    "green tea",
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new JoinedLogin(
                                    new GivenClientLogin("ada", "green tea"),
                                    new GivenClientLogin("bob", "black tea")
                                ),
                                new Post("/orders", () => "Green tea")
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders") { Headers = { { "Sec-Fetch-Site", sender } } }
                )
            ).Status
        );

    [Theory]
    [InlineData("/orders", """[{"BasicAuthLogin":[]},{"OpenIdLogin":[]}]""")]
    [InlineData("/login", "")]
    public async Task DescribesEachLoginOnce(string path, string logins)
    {
        var login = new GivenClientLogin("ada", "green tea");
        var providerLogin = new OpenIdLogin(new ShopSettings());

        Assert.Equal(
            logins,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new ProviderPages(providerLogin),
                        new Closed(
                            new JoinedLogin(login, providerLogin, login),
                            new Get("/orders", () => "Green tea")
                        )
                    ),
                    "paths",
                    path,
                    "get",
                    "security"
                ).Answer("/openapi.json")
            ).Body
        );
    }
}
