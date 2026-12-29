using AspDeck.Ingredient;

namespace AspDeck.Route;

/// <summary>
/// Route with further features.
/// </summary>
// It throws as it is configured if the route takes no such feature.
public sealed class FeaturedRoute<TOptions>(
    string name,
    IRoute inner,
    params IFeature<TOptions>[] features
) : RouteEnvelope(
    new FeaturedIngredient<TOptions>(
        name,
        new AsIngredient(inner.Configure),
        features
    ).Configure,
    inner.Map
);
