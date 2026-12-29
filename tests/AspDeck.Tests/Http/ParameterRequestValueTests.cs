using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class ParameterRequestValueTests
{
    [Fact]
    public async Task HandsOverUser() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"ben\""),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ben"),
                    new Routes(
                        new Closed(
                            new CookieReadingLogin(),
                            new Get("/me")
                                .Taking(new LoggedInUserValue())
                                .Responding(user => user.Name, new Ok())
                        )
                    )
                )
            ).Answer("/me")
        );

    [Fact]
    public async Task RefusesUserOnOpenRouteBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/me")
                        .Taking(new LoggedInUserValue())
                        .Responding(user => user.Name, new Ok())
                )
            );

        Assert.Contains(
            "/me takes a User and is open for everyone",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesMissingValueBehindOneOfTheSameKind() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/notes/{name?}")
                                .Taking(new JsonBody<string>(), new RouteValue<string>("name"))
                                .Responding((_, name) => name, new Ok())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/notes")
                    {
                        Content = new StringContent("\"tea\"", null, "application/json")
                    }
                )
            ).Status
        );
}
