using AspDeck.Ingredient;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JoinedIngredientTests
{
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
