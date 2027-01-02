using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Warning in the log when an app starts, if the function finds a reason for it.
/// </summary>
public sealed class StartWarning(string warning, Func<IServiceProvider, bool> hasReason) : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services.AddKeyedSingleton<Func<IServiceProvider, string[]>>(
            typeof(StartWarning),
            services => hasReason(services) ? [warning] : []
        )
    )
);
