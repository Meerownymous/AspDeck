using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that behaves as the given one.
/// </summary>
public abstract class IngredientEnvelope(
    IIngredient inner
) : IIngredient
{
    public WebApplicationBuilder Configured(WebApplicationBuilder builder) =>
        inner.Configured(builder);

    public WebApplication Configured(WebApplication app) =>
        inner.Configured(app);
}