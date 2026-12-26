using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Authentication;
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
            await new BasicLoginAnswers("ada", secret, new BasicLoginApp(secret))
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
            await new BasicLoginAnswers(clientId, secret, new BasicLoginApp("green tea"))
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
            await new BasicLoginAnswers(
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
            await new BasicLoginAnswers(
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
    [InlineData("ClientId")]
    [InlineData("Secret")]
    public async Task RefusesMissingSettingBeforeStart(string name)
    {
        using var app =
            new TestedApp(
                new BasicLogin(
                    new GivenSettings((name, "ada"))
                )
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task RefusesEmptySecretBeforeStart()
    {
        using var app = new BasicLoginApp("");

        Assert.Equal(
            "The setting \"Secret\" of the BasicLogin is empty.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
