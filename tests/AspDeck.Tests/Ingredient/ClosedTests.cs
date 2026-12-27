using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class ClosedTests
{
    [Fact]
    public async Task LetsClientInBesideOtherSchemeInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Routes(new Get("/orders", [Authorize] () => "Green tea")),
                new Closed(
                    new BasicAuth(
                        new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication("Cookies")
                        .AddCookie("Cookies")
                )
            )
        )
        {
            answers.Add(
                await new CredentialsSendingAnswers("ada", "green tea", new TestedApp(ingredients))
                    .Answer(new HttpRequestMessage(HttpMethod.Get, "/orders"))
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "Green tea"), PERMUTATIONS_OF_THREE),
            answers
        );
    }

    [Fact]
    public async Task KeepsStricterPolicyInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Routes(new Get("/orders", () => "Green tea")),
                new Closed(
                    new BasicAuth(
                        new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options =>
                        options.FallbackPolicy =
                            new AuthorizationPolicyBuilder()
                                .RequireRole("admin")
                                .Build()
                    )
                )
            )
        )
        {
            answers.Add(
                await new CredentialsSendingAnswers("ada", "green tea", new TestedApp(ingredients))
                    .Answer(new HttpRequestMessage(HttpMethod.Get, "/orders"))
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.Forbidden, ""), PERMUTATIONS_OF_THREE),
            answers
        );
    }

    [Theory]
    [InlineData("/closed")]
    [InlineData("/authorized")]
    public async Task LetsClientInBesideSchemeWithoutDefault(string path)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new BasicAuthApp(
                    "green tea",
                    new Routes(
                        new Get("/closed", () => "Green tea"),
                        new Get("/authorized", [Authorize] () => "Green tea")
                    ),
                    new AsIngredient(builder =>
                        builder.Services
                            .AddAuthentication()
                            .AddCookie("Cookies")
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
        );
    }

    [Theory]
    [InlineData("/closed")]
    [InlineData("/authorized")]
    public async Task TurnsDownMissingLoginBesideCookies(string path)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new BasicAuthApp(
                "green tea",
                new Routes(
                    new Get("/closed", () => "Green tea"),
                    new Get("/authorized", [Authorize] () => "Green tea")
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication("Cookies")
                        .AddCookie("Cookies")
                )
            ).Answer(path)
        );
    }

    [Theory]
    [InlineData("/closed")]
    [InlineData("/authorized")]
    public async Task LetsUserOfDefaultSchemeIn(string path)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CookieSendingAnswers(
                new BasicAuthApp(
                    "green tea",
                    new Routes(
                        new Get("/closed", () => "Green tea"),
                        new Get("/authorized", [Authorize] () => "Green tea")
                    ),
                    new CookieLogin("Cookies")
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
        );
    }

    [Theory]
    [InlineData("/products", HttpStatusCode.OK, "Green tea")]
    [InlineData("/orders", HttpStatusCode.Unauthorized, "")]
    [InlineData("/settings/theme", HttpStatusCode.Unauthorized, "")]
    [InlineData("/unknown", HttpStatusCode.NotFound, "")]
    public async Task ClosesGivenRoutesAlone(string path, HttpStatusCode status, string body)
    {
        Assert.Equal(
            new Answer(status, body),
            await new TestedApp(
                new Closed(
                    new BasicAuth(
                        new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                    ),
                    new Get("/orders", () => "Two green teas"),
                    new RouteGroup("/settings", new Get("/theme", () => "dark"))
                ),
                new Routes(new Get("/products", () => "Green tea"))
            ).Answer(path)
        );
    }

    [Theory]
    [InlineData("/orders", "ada", "green tea", HttpStatusCode.OK)]
    [InlineData("/orders", "bob", "black tea", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", "bob", "black tea", HttpStatusCode.OK)]
    [InlineData("/admin", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/claims", "bob", "black tea", HttpStatusCode.Unauthorized)]
    public async Task LetsInOwnClientOfRoutesAlone(string path, string clientId, string secret, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new BasicAuthApp(
                        "red tea",
                        new Closed(
                            new BasicAuth(
                                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                            ),
                            new Get("/orders", () => "Two green teas")
                        ),
                        new Closed(
                            new BasicAuth(
                                new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                            ),
                            new Get("/admin", () => "All orders")
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );
    }

    [Theory]
    [InlineData("/orders")]
    [InlineData("/admin")]
    public async Task TurnsDownClientOfAppOnGivenRoutes(string path)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new BasicAuthApp(
                    "green tea",
                    new Closed(
                        new BasicAuth(
                            // The same client id has another secret here.
                            new GivenSettings(("ClientId", "ada"), ("Secret", "black tea"))
                        ),
                        new Get("/orders", () => "Two green teas"),
                        new Get("/admin", [Authorize] () => "All orders")
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
        );
    }

    [Theory]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", HttpStatusCode.Forbidden)]
    public async Task TurnsDownOtherLoginOnGivenRoutes(string path, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new BasicAuthApp(
                        "green tea",
                        new Closed(
                            new BasicAuth(
                                new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                            ),
                            new Get("/orders", () => "Two green teas"),
                            new Get("/admin", [Authorize(AuthenticationSchemes = "Cookies")] () => "All orders")
                        ),
                        // A cookie can hold the user of another BasicAuth.
                        new CookieLogin("BasicAuth")
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );
    }

    [Fact]
    public async Task RefusesMissingSettingOfGivenRoutesBeforeStart()
    {
        using var app =
            new TestedApp(
                new Closed(
                    new BasicAuth(
                        new GivenSettings(("ClientId", "ada"))
                    ),
                    new Get("/orders", () => "Two green teas")
                )
            );

        Assert.Contains(
            "\"Secret\" is missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/help", HttpStatusCode.OK)]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    public async Task LetsOpenInsideOpenRoute(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new TestedApp(
                    new Closed(
                        new BasicAuth(
                            new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                        ),
                        new Get("/orders", () => "Two green teas"),
                        new Open(
                            new EveryoneAccess(),
                            new Get("/help", () => "Ask Ada")
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("/access", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/access", "bob", "black tea", HttpStatusCode.Forbidden)]
    [InlineData("/nested", "bob", "black tea", HttpStatusCode.Forbidden)]
    [InlineData("/authorized", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/authorized", "bob", "black tea", HttpStatusCode.OK)]
    public async Task HandsItsLoginToOpenInside(string path, string clientId, string secret, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new BasicAuthApp(
                        "green tea",
                        new Closed(
                            new BasicAuth(
                                new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                            ),
                            new Open(
                                new ClientAccess("ada"),
                                new Get("/access", () => "Green tea"),
                                new Open(
                                    new EveryoneAccess(),
                                    new Get("/nested", () => "Green tea")
                                )
                            ),
                            new Open(
                                new EveryoneAccess(),
                                new Get("/authorized", [Authorize] () => "Green tea")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Theory]
    [InlineData("/orders", HttpStatusCode.OK)]
    [InlineData("/drafts", HttpStatusCode.OK)]
    [InlineData("/settings", HttpStatusCode.Redirect)]
    [InlineData("/api", HttpStatusCode.Unauthorized)]
    public async Task TakesLoginWrittenByApp(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Closed(
                            new NamedCookieLogin("editor"),
                            new Get("/orders", () => "Green tea"),
                            new Open(
                                new RoleAccess("editor"),
                                new Get("/drafts", () => "Green tea")
                            ),
                            new Open(
                                new RoleAccess("admin"),
                                new Get("/settings", () => "dark")
                            )
                        ),
                        new Closed(
                            new BasicAuth(
                                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                            ),
                            new Get("/api", () => "Green tea")
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Theory]
    [InlineData("/orders")]
    [InlineData("/invoices")]
    public async Task SharesLoginWithOther(string path)
    {
        var login =
            new BasicAuth(
                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
            );

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new TestedApp(
                    new Closed(login, new Get("/orders", () => "Green tea")),
                    new Closed(login, new Get("/invoices", () => "Green tea"))
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
        );
    }
}
