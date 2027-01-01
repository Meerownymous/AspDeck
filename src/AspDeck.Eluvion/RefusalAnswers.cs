using AspDeck.Feature;
using AspDeck.Ingredient;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Eluvion;

/// <summary>
/// Ingredient that sets the answers of the whole app to refusals.
/// </summary>
// A common refusal without an answer here keeps its usual one. It throws during configuration if the app has another one.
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
