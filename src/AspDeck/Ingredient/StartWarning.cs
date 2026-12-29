using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Warning in the log of an app that starts, if the function finds a reason for it.
/// </summary>
// The function is asked once, as soon as the app knows its addresses.
// Beside a StopAtWarnings the app does not start for such a reason.
public sealed class StartWarning(string warning, Func<IServiceProvider, bool> hasReason) : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services.AddKeyedSingleton<Func<IServiceProvider, string[]>>(
            typeof(StartWarning),
            services => hasReason(services) ? [warning] : []
        )
    )
);
