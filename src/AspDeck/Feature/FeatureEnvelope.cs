using Microsoft.Extensions.Hosting;

namespace AspDeck.Feature;

/// <summary>
/// Feature that is made of the given function.
/// </summary>
public abstract class FeatureEnvelope<TOptions>(Action<TOptions, IHostEnvironment> configure) : IFeature<TOptions>
{
    /// <summary>
    /// Feature that behaves like the given object.
    /// </summary>
    public FeatureEnvelope(IFeature<TOptions> inner) : this(inner.Configure)
    { }

    public void Configure(TOptions options, IHostEnvironment environment) => configure(options, environment);
}
