using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that keeps the personal data in the lines of AspDeck and ASP.NET out of the log.
/// </summary>
// Lines of ASP.NET with the path or query of a request are not written.
// Lines of the app stay whole, but for the values that a ShownFields names.
// It throws as it is configured if the app has another one.
public sealed class LogWithoutPersonalData(params IFeature<IServiceCollection>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "personal data in the log",
        nameof(LogWithoutPersonalData),
        new AsIngredient(builder =>
        {
            builder.Host.Properties[nameof(LogWithoutPersonalData)] = true;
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
    public LogWithoutPersonalData(LogWithoutPersonalData log, params IFeature<IServiceCollection>[] features) : this(
        [.. log.features, .. features]
    )
    { }
}
