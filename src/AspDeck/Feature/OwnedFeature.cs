using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Feature;

/// <summary>
/// All features of one owner as one.
/// </summary>
public sealed class OwnedFeature<TOptions>(FeatureOwner<TOptions> owner, IServiceProvider services) : FeatureEnvelope<TOptions>(
    (options, environment) =>
        new JoinedFeature<TOptions>(
            services
                .GetKeyedServices<IFeature<TOptions>>(owner)
                .ToArray()
        ).Configure(options, environment)
);
