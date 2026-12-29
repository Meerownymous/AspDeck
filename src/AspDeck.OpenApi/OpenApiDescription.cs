using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.OpenApi;

/// <summary>
/// Description of the routes of an app at /openapi.json, open to everyone and in development alone.
/// </summary>
// It throws as it is configured if the app has no Routes.
public sealed class OpenApiDescription(params IFeature<OpenApiOptions>[] features) : IngredientEnvelope(
    new AsIngredient(
        builder =>
        {
            if (builder.Environment.IsDevelopment())
                AddRoute(
                    builder,
                    new Open(
                        new EveryoneAccess(),
                        new OpenApiRoute(features)
                    )
                );
        },
        Place.Address,
        app => RefuseMissingRoutes(app.Services)
    )
)
{
    private static void AddRoute(WebApplicationBuilder builder, IRoute route)
    {
        route.Configure(builder);
        builder.Services.AddKeyedSingleton<IRoute>(typeof(Routes), route);
    }

    private static void RefuseMissingRoutes(IServiceProvider services)
    {
        if (
            services
                .GetKeyedServices<string>(typeof(Routes))
                .Any() is false
        )
            throw new InvalidOperationException(
                $"The app has an {nameof(OpenApiDescription)} and no {nameof(Routes)}. Add {nameof(Routes)} to it."
            );
    }
}
