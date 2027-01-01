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

    [Theory]
    [InlineData("new WebApp(new Shared.SharedAnswers())")]
    [InlineData("new WebApp(Shared.Shelf.Field)")]
    [InlineData("new WebApp(Shared.Shelf.Property)")]
    [InlineData("new WebApp(Shared.Shelf.Method())")]
    [InlineData("new WebApp(Shared.Shelf.Any<IIngredient>())")]
    [InlineData("new WebApp((IIngredient)Shared.Shelf.Hidden)")]
    [InlineData("new WebApp(Shared.Shelf.Hidden is IIngredient hidden ? hidden : new Routes())")]
    [InlineData("new WebApp(new RefusalAnswers(Shared.Shelf.Feature()))")]
    [InlineData("new WebApp(new System.Collections.Generic.List<IIngredient>(new Shared.Listed()).ToArray())")]
    [InlineData("new WebApp(Activator.CreateInstance<Shared.SharedAnswers>())")]
    [InlineData("new WebApp((IIngredient)Activator.CreateInstance(typeof(Shared.SharedAnswers)))")]
    [InlineData("new WebApp(new AsIngredient(builder => Shared.Shelf.Fill(builder.Services)))")]
    [InlineData("new WebApp(new AsIngredient(Shared.Shelf.Build))")]
    [InlineData("new WebApp(Shared.Shelf.Builder)")]
    [InlineData("new WebApp(new AsIngredient(builder => builder.Services.AddKeyedSingleton<ICaseAnswer>(typeof(SoldOut), new Conflict409())))")]
    public void PassesAnswerThatMayComeFromElsewhere(string app) =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode($"{app}, ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())"),
                new CodeCompilationScalar(new SharedCode())
                    .Value()
            )
        );

    [Theory]
    [InlineData("public sealed class OwnAnswers : Shared.OpenAnswers;")]
    [InlineData("public sealed class Site(params IIngredient[] more) { public object App() => new WebApp(more); }")]
    [InlineData("public sealed class Site(Func<WebApplicationBuilder> builder) { public object App() => new WebApp(builder); }")]
    [InlineData("public sealed class Site { public IIngredient More { get; init; } }")]
    [InlineData("public interface ISite { IIngredient[] More(); }", ", new WebApp(((ISite)null).More())")]
    [InlineData("public static class Made { public static object Answer<T>() where T : IRefusal => new AnswerTo<T>(new Conflict409()); }")]
    [InlineData("public static class Made { public static object App<T>() where T : IIngredient, new() => new WebApp(new T()); }")]
    public void PassesAnswerThatMayBeHandedIn(string declaration, string more = "") =>
        Assert.Empty(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    $"new WebApp(), ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200()){more}",
                    declaration
                ),
                new CodeCompilationScalar(new SharedCode())
                    .Value()
            )
        );

    [Theory]
    [InlineData("new WebApp(new Url(\"http://localhost\"), new Routes(), new RefusalAnswers(), new AspDeck.Testing.TestLogin(\"ada\"))")]
    [InlineData("new WebApp(() => WebApplication.CreateBuilder(new string[0]), new Url(\"http://localhost\"))")]
    [InlineData("new WebApp(new AsIngredient(builder => builder.Services.AddSingleton(\"tea\").AddHttpClient()))")]
    [InlineData("new WebApp(new Url($\"http://localhost:{Shared.Shelf.Count}\"))")]
    [InlineData("new WebApp(new OwnUrl())")]
    public void ReportsBesideKnownIngredients(string app) =>
        Assert.Single(
            new ReportedMessages(
                new UnansweredRefusalRule(),
                new RefusalCode(
                    $"{app}, ordering.Taking(new RouteValue<int>(\"id\")).Responding(new Ok200())",
                    "public sealed class OwnUrl() : IngredientEnvelope(new Url(\"http://localhost\"));"
                ),
                new CodeCompilationScalar(new SharedCode())
                    .Value()
            )
        );
}
