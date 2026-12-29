using AspDeck.Route;

namespace AspDeck.Login;

/// <summary>
/// Login with further features.
/// </summary>
// It throws as the app is configured if the login takes no such feature.
public sealed class FeaturedLogin<TOptions>(
    string name,
    ILogin inner,
    params IFeature<TOptions>[] features
) : LoginEnvelope(
    () =>
        new FeaturedRoute<TOptions>(
            name,
            inner.Route(),
            features
        ),
    inner.Schemes,
    inner.Knows
);
