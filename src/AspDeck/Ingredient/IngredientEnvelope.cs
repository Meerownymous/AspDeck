using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that is made of the given functions.
/// </summary>
public abstract class IngredientEnvelope(
    Action<WebApplicationBuilder> configureBuilder,
    Action<WebApplication, Place> configureApp
) : IIngredient
{
    /// <summary>
    /// Ingredient that behaves as the given object.
    /// </summary>
    public IngredientEnvelope(IIngredient inner) : this(inner.Configure, inner.Configure)
    { }

    public void Configure(WebApplicationBuilder builder) => configureBuilder(builder);

    public void Configure(WebApplication app, Place place) => configureApp(app, place);
}
