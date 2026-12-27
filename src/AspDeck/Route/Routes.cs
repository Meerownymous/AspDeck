using AspDeck.Ingredient;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// All routes of an app.
/// </summary>
// It throws as it is configured if ASP.NET cannot build the full path of a route, or if an app has a second one.
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "routes",
        nameof(Routes),
        new AsIngredient(
            new JoinedRoute(routes).Configure,
            Place.Routes,
            app =>
            {
                // A login brings routes that stand outside every group and every Open.
                new JoinedRoute(
                    app.Services
                        .GetKeyedServices<IRoute>(typeof(Routes))
                        .ToArray()
                ).Map(app);
                new JoinedRoute(routes)
                    .Map(app);
                VerifyPaths(app);
            }
        )
    )
)
{
    private static void VerifyPaths(IEndpointRouteBuilder endpoints)
    {
        try
        {
            // ASP.NET itself joins the paths at the first request, and one bad path then fails every request.
            foreach (var source in endpoints.DataSources)
                _ = source.Endpoints;
        }
        catch (RoutePatternException exception)
        {
            throw new InvalidOperationException(
                $"The route {exception.Pattern} cannot be built. {exception.Message}",
                exception
            );
        }
    }
}
