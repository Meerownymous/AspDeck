using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient that writes its place into the header Places of each response.
/// </summary>
public sealed class PlaceNotingIngredient(Place place) : IngredientEnvelope(
    new AsIngredient(
        place,
        app => app.Use((context, next) =>
        {
            context.Response.Headers.Append("Places", place.ToString());
            return next(context);
        })
    )
);
