using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using Eluvion.Refusal;
using Microsoft.AspNetCore.Http;
using OneOf;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class ContentGivingCaseAnswerTests
{
    [Fact]
    public async Task GivesContentToAnswerOfRoute() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Gone, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200(), new JsonCaseAnswer(410))
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task GivesContentToAnswerAfterFunction() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Gone, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(order => TypedResults.Ok(order), new JsonCaseAnswer(410))
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task DescribesContentOfAnswerOfRoute() =>
        Assert.Equal(
            """{"description":"Gone","content":{"application/json":{"schema":{"type":"string","format":"uuid"}}}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders/{position}",
                        new OutcomeAtPosition<OneOf<Order, NoSuch<Guid>>>()
                            .Taking(new RouteValue<int>("position"))
                            .Responding(new Ok200(), new JsonCaseAnswer(410))
                    ),
                    "paths",
                    "/orders/{position}",
                    "get",
                    "responses",
                    "410"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task DescribesOwnRefusalAsAnyValue() =>
        Assert.Equal(
            """{"description":"Conflict","content":{"application/json":{"schema":{}},"text/plain":{"schema":{}}}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders/{position}",
                        new OutcomeAtPosition<OneOf<Order, ShortageRefusal>>()
                            .Taking(new RouteValue<int>("position"))
                            .Responding(new Ok200(), new ContentCaseAnswer(409))
                    ),
                    "paths",
                    "/orders/{position}",
                    "get",
                    "responses",
                    "409"
                ).Answer("/openapi.json")
            ).Body
        );
}
