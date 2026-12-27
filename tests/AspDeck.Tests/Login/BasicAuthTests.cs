using System.Net;
using System.Security.Claims;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Ingredient;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Login;

public sealed class BasicAuthTests
{
    [Theory]
    [InlineData("green tea")]
    [InlineData("green:tea:")]
    [InlineData("grüner Tee")]
    public async Task LetsClientInWithoutSecretInClaims(string secret)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """["ada","ada"]"""),
            await new CredentialsSendingAnswers("ada", secret, new BasicAuthApp(secret))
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
            await new CredentialsSendingAnswers(clientId, secret, new BasicAuthApp("green tea"))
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
            await new BasicAuthApp("green tea")
                .Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/claims") { Headers = { { "Authorization", header } } }
                )
        );
    }

    [Fact]
    public async Task TurnsDownMissingLogin()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new BasicAuthApp("green tea")
                .Answer("/claims")
        );
    }

    [Fact]
    public async Task AsksForBasicAuthentication()
    {
        using var app = new BasicAuthApp("green tea");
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
            await new BasicAuthApp(
                "green tea",
                new AsIngredient(
                    Place.BeforeLogin,
                    app => app.Run(context => context.Response.WriteAsync("The login page"))
                )
            ).Answer("/login")
        );
    }

    [Theory]
    [InlineData("ada", "green tea", HttpStatusCode.OK)]
    [InlineData("bob", "black tea", HttpStatusCode.Unauthorized)]
    public async Task KeepsClientsApart(string clientId, string secret, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuth(
                                    new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                                ),
                                new Get("/orders", () => "Green tea")
                            ),
                            new Closed(
                                new BasicAuth(
                                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                ),
                                new ClaimsRoute()
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/claims"))
            ).Status
        );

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
                new BasicAuthApp(
                    environment,
                    "green tea",
                    new JoinedIngredient(
                        new AsIngredient(builder =>
                            builder.Services
                                .AddSingleton<IClaimsTransformation>(new FailingClaimsTransformation())
                        ),
                        new OnError(exception => Results.Text($"Sorry: {exception.Message}", statusCode: 503))
                    )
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
            await new BasicAuthApp(
                environment,
                "green tea",
                new OnError(_ => Results.Text("Sorry", statusCode: 503)),
                new Get("/orders", () => "Green tea"),
                new Get("/orders", () => "Black tea")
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
                new Routes(
                    new Closed(
                        new BasicAuth(
                            new GivenSettings((givenName, "ada"))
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
    [InlineData("", "green tea", "ClientId")]
    [InlineData("ada", "", "Secret")]
    public async Task RefusesEmptySettingBeforeStart(string clientId, string secret, string emptyName)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new BasicAuth(
                            new GivenSettings(("ClientId", clientId), ("Secret", secret))
                        )
                    )
                )
            );

        Assert.Equal(
            $"The setting \"{emptyName}\" of the BasicAuth is empty.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesColonInClientIdBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new BasicAuth(
                            new GivenSettings(("ClientId", "ada:lovelace"), ("Secret", "green tea"))
                        )
                    )
                )
            );

        Assert.Equal(
            "The setting \"ClientId\" of the BasicAuth has a colon.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
