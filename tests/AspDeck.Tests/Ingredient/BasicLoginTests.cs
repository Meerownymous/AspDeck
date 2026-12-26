using System.Net;
using System.Security.Claims;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class BasicLoginTests
{
    [Theory]
    [InlineData("green tea")]
    [InlineData("green:tea:")]
    [InlineData("grüner Tee")]
    public async Task LetsClientInWithoutSecretInClaims(string secret)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """["ada","ada"]"""),
            await new CredentialsSendingAnswers("ada", secret, new BasicLoginApp(secret))
                .Answer(new HttpRequestMessage(HttpMethod.Get, "/claims"))
        );
    }

    [Theory]
    [InlineData("ada", "black tea")]
    [InlineData("ada", "")]
    [InlineData("ada", "green tea ")]
    [InlineData("bob", "green tea")]
    [InlineData("", "")]
    public async Task TurnsDownWrongCredentials(string clientId, string secret)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new CredentialsSendingAnswers(clientId, secret, new BasicLoginApp("green tea"))
                .Answer(new HttpRequestMessage(HttpMethod.Get, "/claims"))
        );
    }

    [Theory]
    [InlineData("Basic")]
    [InlineData("Basic %%%")]
    // It says "ada" without a colon.
    [InlineData("Basic YWRh")]
    // It says "ada:green tea" for another scheme.
    [InlineData("Bearer YWRhOmdyZWVuIHRlYQ==")]
    public async Task TurnsDownBrokenHeader(string header)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new BasicLoginApp("green tea")
                .Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/claims") { Headers = { { "Authorization", header } } }
                )
        );
    }

    [Theory]
    [InlineData("/claims")]
    [InlineData("/unknown")]
    public async Task TurnsDownMissingLogin(string path)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new BasicLoginApp("green tea")
                .Answer(path)
        );
    }

    [Fact]
    public async Task AsksForBasicAuthentication()
    {
        using var app = new BasicLoginApp("green tea");
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/claims");

        Assert.Equal("Basic realm=\"Login\", charset=\"UTF-8\"", $"{response.Headers.WwwAuthenticate}");
    }

    [Fact]
    public async Task LeavesEarlierPlacesOpen()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "The login page"),
            await new BasicLoginApp(
                "green tea",
                new AsIngredient(
                    Place.BeforeLogin,
                    app => app.Run(context => context.Response.WriteAsync("The login page"))
                )
            ).Answer("/login")
        );
    }

    [Theory]
    [InlineData("ada", "green tea")]
    [InlineData("bob", "black tea")]
    public async Task LetsInEachClientOfSeveral(string clientId, string secret)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"""["{clientId}","{clientId}"]"""),
            await new CredentialsSendingAnswers(
                clientId,
                secret,
                new BasicLoginApp(
                    "green tea",
                    new BasicLogin(
                        new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/claims"))
        );
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task LeavesFailedLoginToOnError(string environment)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Sorry: sold out"),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new BasicLoginApp(
                    environment,
                    "green tea",
                    new AsIngredient(builder =>
                        builder.Services
                            .AddSingleton<IClaimsTransformation>(new FailingClaimsTransformation())
                    ),
                    new OnError(exception => Results.Text($"Sorry: {exception.Message}", statusCode: 503))
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/claims"))
        );
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task LeavesFailedChoiceOfRouteToOnError(string environment)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Sorry"),
            await new BasicLoginApp(
                environment,
                "green tea",
                new Routes(
                    new Get("/orders", () => "Green tea"),
                    new Get("/orders", () => "Black tea")
                ),
                new OnError(_ => Results.Text("Sorry", statusCode: 503))
            ).Answer("/orders")
        );
    }

    [Theory]
    [InlineData("ClientId", "Secret")]
    [InlineData("Secret", "ClientId")]
    public async Task RefusesMissingSettingBeforeStart(string givenName, string missingName)
    {
        using var app =
            new TestedApp(
                new BasicLogin(
                    new GivenSettings((givenName, "ada"))
                )
            );

        Assert.Contains(
            $"\"{missingName}\" is missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("", "green tea", "ClientId")]
    [InlineData("ada", "", "Secret")]
    public async Task RefusesEmptySettingBeforeStart(string clientId, string secret, string emptyName)
    {
        using var app =
            new TestedApp(
                new BasicLogin(
                    new GivenSettings(("ClientId", clientId), ("Secret", secret))
                )
            );

        Assert.Equal(
            $"The setting \"{emptyName}\" of the BasicLogin is empty.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesColonInClientIdBeforeStart()
    {
        using var app =
            new TestedApp(
                new BasicLogin(
                    new GivenSettings(("ClientId", "ada:lovelace"), ("Secret", "green tea"))
                )
            );

        Assert.Equal(
            "The setting \"ClientId\" of the BasicLogin has a colon.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task LetsClientInBesideOtherSchemeInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Routes(new Get("/orders", [Authorize] () => "Green tea")),
                new BasicLogin(
                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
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
                new BasicLogin(
                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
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
                new BasicLoginApp(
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
            await new BasicLoginApp(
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
        using var app =
            new BasicLoginApp(
                "green tea",
                new Routes(
                    new Get("/closed", () => "Green tea"),
                    new Get("/authorized", [Authorize] () => "Green tea"),
                    new Get(
                        "/cookie",
                        [AllowAnonymous] () =>
                            Results.SignIn(
                                new ClaimsPrincipal(
                                    new ClaimsIdentity("Cookies")
                                )
                            )
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication("Cookies")
                        .AddCookie("Cookies")
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var signedIn = await client.GetAsync("/cookie");
        client.DefaultRequestHeaders.Add(
            "Cookie",
            signedIn.Headers.GetValues("Set-Cookie")
        );

        Assert.Equal(
            "Green tea",
            await client.GetStringAsync(path)
        );
    }
}
