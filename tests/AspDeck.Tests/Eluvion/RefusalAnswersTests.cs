using System.Net;
using AspDeck.Eluvion;
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class RefusalAnswersTests
{
    [Fact]
    public async Task ReplacesUsualAnswer() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Gone, "7"),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(new AnswerTo<NoSuch>(new JsonCaseAnswer(410))),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task ReplacesUsualAnswerWithoutResponding() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Gone, "7"),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(new AnswerTo<NoSuch>(new JsonCaseAnswer(410))),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task KeepsUsualAnswerToOthers() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Conflict, "Shipped"),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(new AnswerTo<NoSuch>(new JsonCaseAnswer(410))),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, Conflict>>(new Conflict("Shipped"))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task PrefersExactRefusal() =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(
                        new AnswerTo<NoSuch<int>>(new NotFound404()),
                        new AnswerTo<NoSuch>(new JsonCaseAnswer(410))
                    ),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task TakesLastOfSeveralAnswers() =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(
                        new AnswerTo<NoSuch>(new JsonCaseAnswer(410)),
                        new AnswerTo<NoSuch>(new NotFound404())
                    ),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(7))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task AnswersOwnRefusal() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Conflict, """{"left":1}"""),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(new AnswerTo<ShortageRefusal>(new ContentCaseAnswer(409))),
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<OneOf<Order, ShortageRefusal>>(new ShortageRefusal(1))
                                .Taking(new RouteValue<int>("position"))
                                .Responding(new Ok200())
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task RefusesSecondRefusalAnswers()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            using var app =
                new TestedApp(
                    new RefusalAnswers(),
                    new RefusalAnswers()
                );
            await app.StartAsync();
        });
    }
}
