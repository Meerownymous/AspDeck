using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient made of functions, acting at one place.
/// </summary>
public sealed class AsIngredient(
    Action<WebApplicationBuilder> configureBuilder,
    Place place,
    Action<WebApplication> configureApp
) : IngredientEnvelope(
    configureBuilder,
    (app, askedPlace) =>
    {
        if (askedPlace == place)
            configureApp(app);
    }
)
{
    /// <summary>
    /// Ingredient without services of its own.
    /// </summary>
    public AsIngredient(Place place, Action<WebApplication> configureApp) : this(_ => { }, place, configureApp)
    { }

    /// <summary>
    /// Ingredient that acts at no place.
    /// </summary>
    public AsIngredient(Action<WebApplicationBuilder> configureBuilder) : this(configureBuilder, Place.Address, _ => { })
    { }
}
