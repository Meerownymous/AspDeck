using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class TakingRouteTests
{
    [Fact]
    public async Task RefusesRouteWithoutMethod()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/todos").Taking(new JsonBody<NewTodo>())
                )
            );

        Assert.Equal(
            "The route POST /todos cannot be built. It takes values and has no method. Name one with .Responding(…).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRouteWithAnswerOfItsOwn()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/todos", () => "todos")
                        .Taking()
                        .Responding(() => "todos", new Ok())
                )
            );

        Assert.Equal(
            "The route GET /todos has several answers. Leave one of them.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task AnswersToEachVerb(string verb) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{verb} 1 2 3\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new VerbRoutes())
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(verb), "/three/1/2/3"))
        );

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task TakesNothingAtEachVerb(string verb) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{verb}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new VerbRoutes())
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(verb), "/none"))
        );

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task TakesTwoValuesAtEachVerb(string verb) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{verb} 1 2\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new VerbRoutes())
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(verb), "/two/1/2"))
        );

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task TakesOneValueAtEachVerb(string verb) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{verb} 1\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new VerbRoutes())
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(verb), "/one/1"))
        );
}
