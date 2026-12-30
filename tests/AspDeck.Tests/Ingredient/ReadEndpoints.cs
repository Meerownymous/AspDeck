using AspDeck.Ingredient;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient that reads every endpoint of an app.
/// </summary>
public sealed class ReadEndpoints() : IngredientEnvelope(
    new AsIngredient(Place.Routes, app => Read(app))
)
{
    private static void Read(IEndpointRouteBuilder endpoints)
    {
        foreach (var source in endpoints.DataSources)
            _ = source.Endpoints;
    }
}
