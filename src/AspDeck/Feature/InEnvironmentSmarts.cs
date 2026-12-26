using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Smarts that keep a feature to one environment.
/// </summary>
public static class InEnvironmentSmarts
{
    /// <summary>
    /// Feature that works in the named environment alone.
    /// </summary>
    public static IFeature<TOptions> In<TOptions>(this IFeature<TOptions> feature, string environment) =>
        new InEnvironment<TOptions>(environment, feature);

    /// <summary>
    /// Feature that works in development alone.
    /// </summary>
    public static IFeature<TOptions> InDevelopment<TOptions>(this IFeature<TOptions> feature) =>
        new InEnvironment<TOptions>(Environments.Development, feature);

    /// <summary>
    /// Feature that works in production alone.
    /// </summary>
    public static IFeature<TOptions> InProduction<TOptions>(this IFeature<TOptions> feature) =>
        new InEnvironment<TOptions>(Environments.Production, feature);
}
