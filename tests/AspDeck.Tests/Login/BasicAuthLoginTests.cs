using System.Collections.Concurrent;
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
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Login;

public sealed class BasicAuthLoginTests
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
    public async Task TurnsDownBrokenHeader(string header)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(new BasicAuthApp("green tea"))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/claims") { Headers = { { "Authorization", header } } }
                )
        );
    }

    [Theory]
    [InlineData("Basic", "ada")]
    [InlineData("Bearer", "ada:green tea")]
    public async Task TurnsDownMissingColonAndOtherScheme(string scheme, string credentials)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(new BasicAuthApp("green tea"))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/claims")
                    {
                        Headers = { { "Authorization", $"{scheme} {new Base64Encoded(credentials).Str()}" } }
                    }
                )
        );
    }

    [Fact]
    public async Task TurnsDownMissingLogin()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(new BasicAuthApp("green tea"))
                .Answer("/claims")
        );
    }

    [Theory]
    [InlineData("ada", "green tea", 0)]
    [InlineData("ada", "black tea", 1)]
    [InlineData("bob", "black tea", 1)]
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
                        new GivenClientLogin("ada", "green tea"),
                        new Get("/orders", () => "Green tea")
                    ),
                    new Closed(
                        new GivenClientLogin("bob", "black tea"),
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
            await new HostAnswers(
                new BasicAuthApp(
                    "green tea",
                    new AsIngredient(
                        Place.BeforeLogin,
                        app => app.Run(context => context.Response.WriteAsync("The login page"))
                    )
                )
            ).Answer("/login")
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
            await new HostAnswers(
                new BasicAuthApp(
                    environment,
                    "green tea",
                    new OnError(_ => Results.Text("Sorry", statusCode: 503)),
                    new Get("/orders", () => "Green tea"),
                    new Get("/orders", () => "Black tea")
                )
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
                        new BasicAuthLogin(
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
                        new BasicAuthLogin(
                            new GivenSettings(("ClientId", clientId), ("Secret", secret))
                        )
                    )
                )
            );

        Assert.Equal(
            $"The setting \"{emptyName}\" of the BasicAuthLogin is empty.",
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
                        new BasicAuthLogin(
                            new GivenSettings(("ClientId", "ada:lovelace"), ("Secret", "green tea"))
                        )
                    )
                )
            );

        Assert.Equal(
            "The setting \"ClientId\" of the BasicAuthLogin has a colon.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
