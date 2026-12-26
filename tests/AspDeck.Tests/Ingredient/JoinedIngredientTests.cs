using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JoinedIngredientTests
{
    [Fact]
    public void ThrowsEveryFailure()
    {
        var joined =
            new JoinedIngredient(
                new AsIngredient(_ => throw new TimeoutException()),
                new AsIngredient(_ => throw new InvalidOperationException())
            );

        Assert.Equal(
            2,
            Assert.Throws<AggregateException>(() =>
                joined.Configure(
                    WebApplication.CreateBuilder([])
                )
            ).InnerExceptions.Count
        );
    }

    [Fact]
    public async Task KeepsOrderAtOnePlace()
    {
        var actedNames = new List<string>();
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new JoinedIngredient(
                    new AsIngredient(Place.Routes, _ => actedNames.Add("login")),
                    new AsIngredient(Place.Routes, _ => actedNames.Add("orders"))
                )
            );
        await app.StartAsync();

        Assert.Equal(["login", "orders"], actedNames);
    }
}
