using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that keeps the personal data in the lines of AspDeck and ASP.NET out of the log.
/// </summary>
// It leaves out each line of ASP.NET with the path or query of a request.
// It throws as it is configured if the app has another one.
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
    /// The given ingredient with further features.
    /// </summary>
    public RedactedLog(RedactedLog log, params IFeature<IServiceCollection>[] features) : this(
        [.. log.features, .. features]
    )
    { }
}
