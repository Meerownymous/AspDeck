using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using AspDeck.Tests.Route;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class NamedRoleTests
{
    [Theory]
    [InlineData("ada", "green tea", HttpStatusCode.OK)]
    [InlineData("bob", "black tea", HttpStatusCode.Forbidden)]
    [InlineData("Ada", "white tea", HttpStatusCode.Forbidden)]
    [InlineData("ada", "black tea", HttpStatusCode.Unauthorized)]
    public async Task BelongsToClientWithName(string clientId, string secret, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new NamedRole("admin", "ada"),
                        new Routes(
                            new Closed(
                                new JoinedLogin(
                                    new GivenClientLogin("ada", "green tea"),
                                    new GivenClientLogin("bob", "black tea"),
                                    new GivenClientLogin("Ada", "white tea")
                                ),
                                new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/settings"))
            ).Status
        );

    [Fact]
    public async Task BelongsToClientWithApiKey() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        new NamedRole("admin", "ada"),
                        new Routes(
                            new Closed(
                                new ApiKeyLogin("ada", new GivenSettings(("ada", "green-tea"))),
                                new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/settings")
                    {
                        Headers = { { "Authorization", "Bearer green-tea" } }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("ada", "/settings", HttpStatusCode.OK)]
    [InlineData("ada", "/drafts", HttpStatusCode.OK)]
    [InlineData("ada", "/invoices", HttpStatusCode.Forbidden)]
    [InlineData("bob", "/settings", HttpStatusCode.OK)]
    [InlineData("bob", "/drafts", HttpStatusCode.Forbidden)]
    [InlineData("cem", "/settings", HttpStatusCode.Forbidden)]
    [InlineData("cem", "/invoices", HttpStatusCode.OK)]
    public async Task CountsBesideOtherNamedRoles(string userName, string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin(userName),
                        new NamedRole("admin", "ada"),
                        new NamedRole("admin", "bob"),
                        new NamedRole("editor", "ada"),
                        new NamedRole("accountant", "cem"),
                        new RoleRoutes()
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData(true, "/settings", HttpStatusCode.OK)]
    [InlineData(true, "/drafts", HttpStatusCode.OK)]
    [InlineData(true, "/invoices", HttpStatusCode.OK)]
    [InlineData(false, "/settings", HttpStatusCode.OK)]
    [InlineData(false, "/drafts", HttpStatusCode.OK)]
    [InlineData(false, "/invoices", HttpStatusCode.OK)]
    public async Task CountsBesideRoles(bool namedFirst, string path, HttpStatusCode status)
    {
        IIngredient named = new NamedRole("admin", "ada");
        IIngredient found = new Roles(user => user.Name == "ada" ? ["editor"] : []);

        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ada", "accountant"),
                        namedFirst ? named : found,
                        namedFirst ? found : named,
                        new RoleRoutes()
                    )
                ).Answer(path)
            ).Status
        );
    }

    [Fact]
    public async Task IgnoresNameFromProvider()
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new NamedRole("admin", "ada"),
                new Routes(
                    new ProviderRoutes(
                        new OpenIdLogin(new ShopSettings()),
                        new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new BrowserAnswers(app, provider)
                    .Answer("/login?returnUrl=/settings")
            ).Status
        );
    }

    [Theory]
    [InlineData("ada", "ada", ClaimsIdentity.DefaultIssuer, HttpStatusCode.OK)]
    [InlineData("42", "ada", ClaimsIdentity.DefaultIssuer, HttpStatusCode.Redirect)]
    [InlineData("ada", "bob", ClaimsIdentity.DefaultIssuer, HttpStatusCode.Redirect)]
    [InlineData("ada", "ada", "https://login.example", HttpStatusCode.Redirect)]
    public async Task NeedsNameThatAppKnowsUserBy(string key, string name, string issuer, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new NamedRole("admin", "ada"),
                        new Routes(
                            new CookieRoute(
                                new ClaimsIdentity(
                                    [
                                        new Claim(ClaimTypes.NameIdentifier, key, ClaimValueTypes.String, issuer),
                                        new Claim(ClaimTypes.Name, name)
                                    ],
                                    "Cookies"
                                )
                            ),
                            new Closed(
                                new CookieReadingLogin(),
                                new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                            )
                        )
                    )
                ).Answer("/settings")
            ).Status
        );

    [Fact]
    public async Task IgnoresUserOfOtherLogin() =>
        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new NamedRole("admin", "ada"),
                        new Routes(
                            new CookieRoute(
                                new ClaimsIdentity([new Claim("sub", "ada"), new Claim("name", "ada")], "Other"),
                                new ClaimsIdentity([new Claim("sub", "bob"), new Claim("name", "bob")], "Cookies")
                            ),
                            new Closed(
                                new CookieReadingLogin(),
                                new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                            )
                        )
                    )
                ).Answer("/settings")
            ).Status
        );

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task RefusesEmptyNameAtStart(string name)
    {
        using var app =
            new TestedApp(
                new NamedRole(
                    "admin",
                    new GivenSettings(("Admin:ClientId", name))
                        .Value("Admin:ClientId")
                )
            );

        Assert.Equal(
            "The user name new GivenSettings((\"Admin:ClientId\", name)).Value(\"Admin:ClientId\") for the role \"admin\" is empty.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public void NamesMissingSetting() =>
        Assert.Contains(
            "The setting \"Admin:ClientId\" is missing",
            Assert.Throws<InvalidOperationException>(() =>
                new NamedRole(
                    "admin",
                    new GivenSettings()
                        .Value("Admin:ClientId")
                )
            ).Message
        );
}
