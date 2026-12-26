using AspDeck.Host;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Web app put together from ingredients in any order.
/// </summary>
public sealed class WebApp(Func<WebApplicationBuilder> builder, params IIngredient[] ingredients) : HostEnvelope(
    () => ConfiguredApp(builder(), new JoinedIngredient(ingredients))
)
{
    /// <summary>
    /// Web app on a standard builder.
    /// </summary>
    public WebApp(params IIngredient[] ingredients) : this(() => WebApplication.CreateBuilder([]), ingredients)
    { }

    /// <summary>
    /// Web app on the given builder.
    /// </summary>
    public WebApp(WebApplicationBuilder builder, params IIngredient[] ingredients) : this(() => builder, ingredients)
    { }

    private static WebApplication ConfiguredApp(WebApplicationBuilder builder, IIngredient ingredient)
    {
        ingredient.Configure(builder);
        var app = builder.Build();
        // The enum declares the places in the order of a request.
        foreach (var place in Enum.GetValues<Place>())
            ingredient.Configure(app, place);
        return app;
    }
}
