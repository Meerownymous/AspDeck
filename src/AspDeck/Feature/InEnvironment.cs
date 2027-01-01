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

/// <summary>
/// Smarts that limit a feature to one environment.
/// </summary>
public static partial class InEnvironmentSmarts
{
    /// <summary>
    /// Feature that only applies in the given environment.
    /// </summary>
    public static IFeature<TOptions> In<TOptions>(this IFeature<TOptions> feature, string environment) =>
        new InEnvironment<TOptions>(environment, feature);
}
