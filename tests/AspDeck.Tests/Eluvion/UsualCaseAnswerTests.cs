using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class UsualCaseAnswerTests
{
    [Theory]
    [InlineData(0, HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData(1, HttpStatusCode.NotFound, "\"00000000-0000-0000-0000-000000000000\"")]
    [InlineData(2, HttpStatusCode.UnprocessableEntity, "An order holds one piece at least.")]
    [InlineData(3, HttpStatusCode.Forbidden, "This is the order of somebody else.")]
    [InlineData(4, HttpStatusCode.Conflict, "The order is on its way.")]
    [InlineData(5, HttpStatusCode.Conflict, "")]
    public async Task AnswersCommonRefusal(int position, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(new TestedApp(new Routes(new CommonRefusalRoute())))
                .Answer($"/orders/{position}")
        );

    [Fact]
    public async Task AnswersIncompleteWithItsContent() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Conflict, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/videos/{position}",
                            new OutcomeAtPosition<OneOf<Order, Incomplete<int>>>(new Incomplete<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/videos/0")
        );

    [Theory]
    [InlineData("404", """{"description":"Not Found","content":{"application/json":{"schema":{"type":"string","format":"uuid"}}}}""")]
    [InlineData("422", """{"description":"Unprocessable Entity","content":{"text/plain":{"schema":{"type":"string"}}}}""")]
    [InlineData("403", """{"description":"Forbidden","content":{"text/plain":{"schema":{"type":"string"}}}}""")]
    [InlineData("409", """{"description":"Conflict","content":{"text/plain":{"schema":{"type":"string"}}}}""")]
    public async Task DescribesCommonRefusal(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new CommonRefusalRoute(),
                    "paths",
                    "/orders/{position}",
                    "get",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task AnswersRefusalAfterFunction() =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(order => TypedResults.Created($"/orders/{order.Id}", order))
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task AnswersRefusalAfterNamedAnswer() =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, SoldOut, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200(), new Conflict409())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task StopsAppWithoutAnswerToRefusal()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/orders/{position}",
                        new OutcomeAtPosition<OneOf<Order, ShortageRefusal>>(new ShortageRefusal(1))
                            .Taking(new RouteValue<int>("position"))
                            .Responding(new Ok200())
                    )
                )
            );

        Assert.Equal(
            "The route GET /orders/{position} cannot be built. The refusal ShortageRefusal has no answer. Name one at the route, "
            + "or for the whole app: new RefusalAnswers(new AnswerTo<ShortageRefusal>(new Conflict409())).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void TakesAnyNumberOfNamedAnswers(int outcomes) =>
        Assert.Empty(
            Enumerable.Range(1, outcomes - 1)
                .SelectMany(named =>
                    new[] { "new Ok200()", "order => TypedResults.Ok(order)" }
                        .Select(first =>
                            string.Join(
                                ", ",
                                Enumerable
                                    .Repeat("new Conflict409()", named - 1)
                                    .Prepend(first)
                            )
                        )
                ).SelectMany(answers =>
                    new CompilerErrors(
                        new OrderingCode(
                            $"""
                            new OutcomeAtPosition<OneOf<Order{string.Concat(Enumerable.Repeat(", global::Replycate.NoSuch<Order>", outcomes - 1))}>>()
                                .Taking(new RouteValue<int>("position"))
                                .Responding({answers})
                            """
                        )
                    )
                )
        );

    [Theory]
    [InlineData("OneOf<Order, string>")]
    [InlineData("OneOf<Order, global::Replycate.Conflict, string>")]
    public void RefusesOutcomeThatIsNoRefusal(string outcome) =>
        Assert.Equal(
            ["CS0619"],
            new CompilerErrors(
                new OrderingCode(
                    $"new OutcomeAtPosition<{outcome}>().Taking(new RouteValue<int>(\"position\")).Responding(new Ok200())"
                )
            )
        );

    [Fact]
    public async Task ListsEachStatusOnce()
    {
        using var app =
            new TestedApp(new Routes(new CommonRefusalRoute()));
        await app.StartAsync();

        Assert.Equal(
            ["200 Order", "400 Void", "403 String", "404 Guid", "409 String", "422 String"],
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
                .Order()
        );
    }
}
