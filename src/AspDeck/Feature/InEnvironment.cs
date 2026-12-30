using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that only applies in one environment.
/// </summary>
public sealed class InEnvironment<TOptions>(string name, IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    (options, environment) =>
    {
        if (environment.IsEnvironment(name))
            inner.Configure(options, environment);
    }
);
