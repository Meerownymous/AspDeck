using AspDeck.Rules;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class UnansweredRefusalRuleTests
{
    [Theory]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "SoldOut")]
    [InlineData("new WebApp(), new Get(\"/{id}\", ordering.Taking(new RouteValue<int>(\"id\")))", "SoldOut")]
    [InlineData("new WebApp(), new Get(\"/{id}\", sale.Taking(new RouteValue<int>(\"id\")))", "SoldOut<int>")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "SoldOut<int>")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut<string>>(new Conflict409())", "SoldOut<int>")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<NoSuch>(new NotFound404())", "SoldOut")]
    [InlineData("new WebApp(), new Get(\"/{id}\", (int id) => OneOf<string, SoldOut>.FromT1(new SoldOut(\"tea\")))", "SoldOut")]
    [InlineData("new WebApp(), new Post(\"/{id}\", (int id) => ordering.Yield(id))", "SoldOut")]
    [InlineData("new WebApp(), new Put(\"/{id}\", async (int id) => await sale.Yield(id))", "SoldOut<int>")]
    [InlineData("new WebApp(), new Patch(\"/{id}\", Found)", "SoldOut")]
    [InlineData("new WebApp(), new Delete(\"/{id}\", new Func<int, ValueTask<SoldOut>>(id => default))", "SoldOut")]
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

    [Fact]
    public void ReportsRefusalOfUseCaseWithoutWish() =>
        Assert.Single(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    "new WebApp(), new Get(\"/sale\", new Sale())",
                    """
                    public sealed class Sale() : UseCaseEnvelope<OneOf<string, SoldOut>>(start =>
                        start.Craft(new global::Eluvion.Craft.AsCraft<ValueTuple, OneOf<string, SoldOut>>(_ => "tea"))
                    );
                    """
                )
            )
        );

    [Fact]
    public void ReportsRefusalOfObjectThatConvertsToFunction() =>
        Assert.Single(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    "new WebApp(), new Get(\"/sale\", new Sale())",
                    """
                    public sealed class Sale
                    {
                        public static implicit operator Func<Task<OneOf<string, SoldOut>>>(Sale sale) =>
                            () => Task.FromResult<OneOf<string, SoldOut>>("tea");
                    }
                    """
                )
            )
        );

    [Theory]
    [InlineData("new WebApp(), search.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200(), new Conflict409())")]
    [InlineData("new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("new WebApp(), sale.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())")]
    [InlineData("new WebApp(), new Get(\"/{id}\", search.Taking(new RouteValue<int>(\"id\")))")]
    [InlineData("new WebApp(), new Get(\"/{id}\", ordering.Taking(new RouteValue<int>(\"id\"))), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("new WebApp(), new Get(\"/{id}\", ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200(), new Conflict409()))")]
    [InlineData("new WebApp(), new Get(\"/{id}\", (int id) => search.Yield(id))")]
    [InlineData("new WebApp(), new Get(\"/{id}\", (int id) => ordering.Yield(id)), new AnswerTo<SoldOut>(new Conflict409())")]
    [InlineData("new WebApp(), new Get(\"/{id}\", (int id) => \"tea\")")]
    [InlineData("new WebApp(), new Func<SoldOut>(() => new SoldOut(\"tea\"))")]
    [InlineData("new WebApp(), new Get(\"/{id}\", (int id) => OneOf<string, int>.FromT0(\"tea\"))")]
    public void PassesOtherCode(string objects) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(objects)
            )
        );

    [Theory]
    [InlineData("new Get(\"/{id}\", closing.Taking(new RouteValue<int>(\"id\")))")]
    [InlineData("new WebApp(), new Get(\"/{id}\", closing.Taking(new RouteValue<int>(\"id\")))")]
    [InlineData("new Get(\"/{id}\", (int id) => OneOf<string, int, NoSuch>.FromT1(1))")]
    public void ReportsSecondGoodOutcome(string objects) =>
        Assert.Equal(
            ["'int' has no answer. The good outcome is 'string' already. Name an answer for each outcome with .Responding(…)."],
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(objects, "", "int")
            )
        );

    [Theory]
    [InlineData("new Get(\"/{id}\", closing.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200(), new Conflict409()))", "int")]
    [InlineData("new Get(\"/{id}\", closing.Taking(new RouteValue<int>(\"id\")))", "Done")]
    [InlineData("new Get(\"/{id}\", closing.Taking(new RouteValue<int>(\"id\")))", "Created<int>")]
    public void PassesAnsweredGoodOutcome(string objects, string outcome) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(objects, "", outcome)
            )
        );

    [Theory]
    [InlineData("new WebApp(new Shared.SharedAnswers())")]
    [InlineData("new WebApp(new Routes(new Shared.SharedRoutes()))")]
    [InlineData("new WebApp(new Shared.SharedLogin().Route() is { } login ? new Routes(login) : new Routes())")]
    public void PassesAppOfSeveralProjects(string app) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode($"{app}, closing.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "", "Shared.Closed"),
                new CodeReferenceScalar(new SharedCode())
                    .Value()
            )
        );

    [Fact]
    public void ReportsBesideProjectWithoutAspDeck() =>
        Assert.Single(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    "new WebApp(), closing.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())", "", "Shared.Closed"
                ),
                new CodeReferenceScalar(
                    new AsText(
                        "namespace Shared; public struct Closed : Replycate.IRefusal { public object Content() => 1; }"
                    )
                ).Value()
            )
        );

    [Theory]
    [InlineData("public sealed class Site(params IIngredient[] more) { public object App() => new WebApp(more); }")]
    [InlineData("public sealed class Site(System.Collections.Generic.List<IRoute> more) { public object App() => more; }")]
    [InlineData("public sealed class Site(ILogin login) { public object App() => login; }")]
    [InlineData("public sealed class Site(IFeature<IServiceCollection> more) { public object App() => new RefusalAnswers(more); }")]
    [InlineData("public sealed class Site { public IIngredient More { get; init; } }")]
    [InlineData("public static class Made { public static object App<T>(T more) where T : IIngredient => new WebApp(more); }")]
    [InlineData("public static class Made { public static object Answer<T>() where T : IRefusal => new AnswerTo<T>(new Conflict409()); }")]
    [InlineData("public static class Made { public static object Answer<T>() => new AnswerTo<SoldOut<T[]>>(new Conflict409()); }")]
    [InlineData("public static class Made { public static object Answer(IServiceCollection all) => all.AddKeyedSingleton<ICaseAnswer>(typeof(SoldOut), new Conflict409()); }")]
    [InlineData("public static class Made { public static object Answer() => new ServiceDescriptor(typeof(ICaseAnswer), typeof(SoldOut), new Conflict409()); }")]
    [InlineData("public static class Made { public static object Answer() => typeof(AnswerTo<>).MakeGenericType(typeof(SoldOut)); }")]
    public void PassesHiddenAnswer(string declaration) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    "new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())",
                    declaration
                )
            )
        );

    [Theory]
    [InlineData("NoSuch")]
    [InlineData("Unacceptable")]
    [InlineData("Forbidden")]
    [InlineData("Conflict")]
    [InlineData("Incomplete")]
    [InlineData("Expired")]
    [InlineData("TooMany")]
    [InlineData("Unavailable<int>")]
    [InlineData("Incomplete<int>")]
    public void PassesCommonRefusal(string refusal) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    "new WebApp(), closing.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())",
                    "",
                    refusal
                )
            )
        );

    [Theory]
    [InlineData("SoldOut<(int A, int B)>", "SoldOut<(int, int)>")]
    [InlineData("SoldOut<dynamic>", "SoldOut<object>")]
    [InlineData("SoldOut<string?>", "SoldOut<string>")]
    [InlineData("SoldOut<(dynamic A, string? B)[]>", "SoldOut<(object, string)[]>")]
    public void PassesAnswerToSameRefusal(string refusal, string answered) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    $"new WebApp(), closing.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()), new AnswerTo<{answered}>(new Conflict409())",
                    "",
                    refusal
                )
            )
        );

    [Theory]
    [InlineData("new WebApp(new Url(\"http://localhost\"), new Routes(), new RefusalAnswers(), new AspDeck.Testing.TestLogin(\"ada\"))")]
    [InlineData("new WebApp(() => WebApplication.CreateBuilder(new string[0]), new Url(\"http://localhost\"))")]
    [InlineData("new WebApp(new AsIngredient(builder => builder.Services.AddSingleton(\"tea\").AddHttpClient()))")]
    [InlineData("new WebApp(new OwnUrl())")]
    public void ReportsBesideKnownIngredients(string app) =>
        Assert.Single(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    $"{app}, ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())",
                    "public sealed class OwnUrl() : IngredientEnvelope(new Url(\"http://localhost\"));"
                )
            )
        );
}
