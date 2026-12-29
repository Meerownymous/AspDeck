using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that refuses a limit without a number and a span above zero.
/// </summary>
// It lets pages of other named websites read the header Retry-After.
public sealed class VerifiedLimit(string name, int requests, TimeSpan span) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        RefuseUselessLimit(name, requests, span);
        builder.Services.TryAddKeyedSingleton<string>(typeof(RequestLimit), "Retry-After");
    })
)
{
    private static void RefuseUselessLimit(string name, int requests, TimeSpan span)
    {
        if (requests < 1 || span <= TimeSpan.Zero)
            throw new InvalidOperationException(
                $"The {name} allows {requests} requests in {span}. "
                + "It needs one request at least, and a span above zero."
            );
    }
}
