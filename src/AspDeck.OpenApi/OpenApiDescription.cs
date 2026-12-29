using AspDeck.Access;
using AspDeck.Feature;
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
// A closed route is missing unless a Described names it, or the description has ShownClosedRoutes.
// It throws as it is configured if the app has no Routes.
public sealed class OpenApiDescription(
    IFeature<OpenApiOptions>[] features,
    params IFeature<EndpointBuilder>[] routeFeatures
) : IngredientEnvelope(
    new AsIngredient(
        builder =>
        {
            if (builder.Environment.IsDevelopment())
                AddRoute(
                    builder,
                    new Open(
                        new EveryoneAccess(),
                        new FeaturedRoute(
                            new JoinedFeature<EndpointBuilder>(routeFeatures),
                            builder.Environment,
                            new OpenApiRoute(features)
                        )
                    )
                );
        },
        Place.Address,
        app => RefuseMissingRoutes(app.Services)
    )
)
{
    private readonly IFeature<OpenApiOptions>[] features = features;
    private readonly IFeature<EndpointBuilder>[] routeFeatures = routeFeatures;

    /// <summary>
    /// Description without features of its route.
    /// </summary>
    public OpenApiDescription(params IFeature<OpenApiOptions>[] features) : this(features, routeFeatures: [])
    { }

    /// <summary>
    /// The given description with further features of its route.
    /// </summary>
    public OpenApiDescription(OpenApiDescription description, params IFeature<EndpointBuilder>[] features) : this(
        description.features,
        [.. description.routeFeatures, .. features]
    )
    { }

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

    private sealed class FeaturedRoute(
        IFeature<EndpointBuilder> feature,
        IHostEnvironment environment,
        IRoute inner
    ) : RouteEnvelope(
        inner.Configure,
        endpoints =>
        {
            var group = endpoints.MapGroup("");
            AddFeature(group, feature, environment);
            inner.Map(group);
        }
    )
    {
        private static void AddFeature(
            IEndpointConventionBuilder route,
            IFeature<EndpointBuilder> feature,
            IHostEnvironment environment
        ) =>
            route.Add(endpoint => feature.Configure(endpoint, environment));
    }
}
