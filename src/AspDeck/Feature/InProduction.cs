using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that only applies in production.
/// </summary>
public sealed class InProduction<TOptions>(IFeature<TOptions> inner) : FeatureEnvelope<TOptions>(
    new InEnvironment<TOptions>(Environments.Production, inner)
);

public static partial class InEnvironmentSmarts
{
    /// <summary>
    /// Feature that only applies in production.
    /// </summary>
    public static IFeature<TOptions> InProduction<TOptions>(this IFeature<TOptions> feature) =>
        new InProduction<TOptions>(feature);
}
