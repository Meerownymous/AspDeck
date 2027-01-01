using System.ComponentModel;
using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using Eluvion;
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

    [Theory]
    [InlineData("usual")]
    [InlineData("named")]
    [InlineData("outcome")]
    public async Task SendsOnlyDeclaredValues(string name) =>
        Assert.Equal(
            "{}",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/usual/{position}",
                                new OutcomeAtPosition<OneOf<Order, NoSuch<EventArgs>>>(
                                    new NoSuch<EventArgs>(new ProgressChangedEventArgs(9, "secret"))
                                ).Taking(new RouteValue<int>("position"))
                                    .Responding(new Ok200())
                            ),
                            new Get("/named/{position}",
                                new OutcomeAtPosition<OneOf<Order, NoSuch<EventArgs>>>(
                                    new NoSuch<EventArgs>(new ProgressChangedEventArgs(9, "secret"))
                                ).Taking(new RouteValue<int>("position"))
                                    .Responding(new Ok200(), new JsonCaseAnswer(410))
                            ),
                            new Get("/outcome/{position}",
                                new OutcomeAtPosition<OneOf<EventArgs, NoSuch>>(new ProgressChangedEventArgs(9, "secret"))
                                    .Taking(new RouteValue<int>("position"))
                                    .Responding(new Ok200())
                            )
                        )
                    )
                ).Answer($"/{name}/0")
            ).Body
        );

    [Fact]
    public async Task DescribesAnyRefusalAsAnyValue() =>
        Assert.Equal(
            """{"description":"Conflict","content":{"application/json":{"schema":{}},"text/plain":{"schema":{}}}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders/{position}",
                        new OutcomeAtPosition<OneOf<Order, IRefusal>>()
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
