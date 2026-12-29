using AspDeck.Feature;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Ingredient;

/// <summary>
/// Allowed origins whose pages call without the cookie of a login.
/// </summary>
// It throws as it is configured around an ingredient without AllowedOrigins.
public sealed class WithoutCookies(IIngredient inner) : IngredientEnvelope(
    new FeaturedIngredient<CorsPolicy>(nameof(WithoutCookies), inner, new NoCookies())
);
