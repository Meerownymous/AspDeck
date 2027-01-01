using AspDeck.Rules;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class UnansweredRefusalRuleTests
{
    [Theory]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "SoldOut")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "SoldOut<int>")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut<string>>(new Conflict409())", "SoldOut<int>")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<NoSuch>(new NotFound404())", "SoldOut")]
    public void ReportsRefusalWithoutAnswer(string objects, string refusal) =>
        Assert.Equal(
            [
                $"'{refusal}' has no answer. Name one at the route, or for the whole app: "
                + $"new RefusalAnswers(new AnswerTo<{refusal}>(new Conflict409()))."
            ],
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(objects)
            )
        );

    [Theory]
    [InlineData("new WebApp(), search.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200(), new Conflict409())")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())")]
    public void PassesOtherCode(string objects) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(objects)
            )
        );
}
