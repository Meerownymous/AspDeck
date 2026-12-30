using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that hands the routes of an app to ASP.NET.
/// </summary>
public sealed class RouteMap() : IngredientEnvelope(
    new AsIngredient(
        Place.Routes,
        app =>
        {
            foreach (var route in app.Services.GetKeyedServices<IRoute>(typeof(RouteMap)))
                route.Map(app);
        }
    )
);
