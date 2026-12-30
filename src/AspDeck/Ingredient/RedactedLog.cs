using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that keeps personal data in log lines of AspDeck and ASP.NET out of the log.
/// </summary>
// It leaves out every ASP.NET line that contains the path or query of a request. It throws during configuration if the app
// has another one.
public sealed class RedactedLog(params IFeature<IServiceCollection>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "personal data in the log",
        nameof(RedactedLog),
        new AsIngredient(builder =>
        {
            builder.Host.Properties[nameof(RedactedLog)] = true;
            new JoinedFeature<IServiceCollection>(features)
                .Configure(builder.Services, builder.Environment);
        })
    )
)
{
    private readonly IFeature<IServiceCollection>[] features = features;

    /// <summary>
    /// The given ingredient with more features.
    /// </summary>
    public RedactedLog(RedactedLog log, params IFeature<IServiceCollection>[] features) : this(
        [.. log.features, .. features]
    )
    { }
}
