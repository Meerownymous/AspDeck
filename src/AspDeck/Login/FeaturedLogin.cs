using AspDeck.Ingredient;
using AspDeck.Route;

namespace AspDeck.Login;

/// <summary>
/// Login with further features.
/// </summary>
// It throws as the app is configured if nothing in the login asks for such features by a FeatureOwner.
public sealed class FeaturedLogin<TOptions>(
    string name,
    ILogin inner,
    params IFeature<TOptions>[] features
) : LoginEnvelope(
    () =>
        new FeaturedRoute(
            name,
            inner.Route(),
            features
        ),
    inner.Schemes,
    inner.Knows
)
{
    private sealed class FeaturedRoute(
        string name,
        IRoute inner,
        IFeature<TOptions>[] features
    ) : RouteEnvelope(
        new FeaturedIngredient<TOptions>(
            name,
            new AsIngredient(inner.Configure),
            features
        ).Configure,
        inner.Map
    );
}
