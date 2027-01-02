using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that sets the answers of the whole app to refusals.
/// </summary>
public sealed class RefusalAnswers(params IFeature<IServiceCollection>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "answers to refusals",
        nameof(RefusalAnswers),
        new AsIngredient(builder =>
            new JoinedFeature<IServiceCollection>(features)
                .Configure(builder.Services, builder.Environment)
        )
    )
);
