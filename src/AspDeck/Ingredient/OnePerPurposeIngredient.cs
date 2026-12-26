using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that refuses to share its purpose with another one in the same app.
/// </summary>
// It throws as the app is configured, and names every ingredient of the purpose.
public sealed class OnePerPurposeIngredient(string purpose, string name, IIngredient inner) : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(
            builder => builder.Services.AddSingleton(new ServedPurpose(purpose, name)),
            // The first place, so it refuses ahead of all the given ingredient does.
            Place.Address,
            app => RefuseSecond(purpose, app.Services)
        ),
        inner
    )
)
{
    private static void RefuseSecond(string purpose, IServiceProvider services)
    {
        var names =
            services.GetServices<ServedPurpose>()
                .Where(served => served.Purpose == purpose)
                .Select(served => served.IngredientName)
                .ToArray();
        if (names.Length > 1)
            throw new InvalidOperationException(
                $"An app can have one ingredient for the {purpose}, and this one has {names.Length}: "
                + $"{string.Join(", ", names)}. Keep one of them."
            );
    }

    private sealed record ServedPurpose(string Purpose, string IngredientName);
}
