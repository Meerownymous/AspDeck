using AspDeck.Ingredient;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class OnePerPurposeIngredientTests
{
    [Fact]
    public async Task NamesEachIngredientOfPurpose()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new OnePerPurposeIngredient("error handling", "ErrorPage", new JoinedIngredient()),
                new OnePerPurposeIngredient("error handling", "ErrorText", new JoinedIngredient())
            );

        Assert.Contains(
            "error handling, and this one has 2: ErrorPage, ErrorText",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesBeforeInnerActs()
    {
        var actedPlaces = new List<Place>();
        using var app =
            new WebApp(
                new OnePerPurposeIngredient(
                    "error handling",
                    "ErrorPage",
                    new AsIngredient(Place.Address, _ => actedPlaces.Add(Place.Address))
                ),
                new OnePerPurposeIngredient("error handling", "ErrorText", new JoinedIngredient())
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Empty(actedPlaces);
    }

    [Fact]
    public async Task ActsBesideOtherPurpose()
    {
        var actedNames = new List<string>();
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new OnePerPurposeIngredient(
                    "error handling",
                    "ErrorPage",
                    new AsIngredient(Place.BeforeRoute, _ => actedNames.Add("ErrorPage"))
                ),
                new OnePerPurposeIngredient(
                    "JSON",
                    "StrictJson",
                    new AsIngredient(Place.Routes, _ => actedNames.Add("StrictJson"))
                )
            );
        await app.StartAsync();

        Assert.Equal(["ErrorPage", "StrictJson"], actedNames);
    }
}
