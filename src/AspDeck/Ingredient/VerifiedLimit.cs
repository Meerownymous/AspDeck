using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that refuses a limit if its number or its time span isn't above zero.
/// </summary>
// It lets pages of the other websites that the app allows read the Retry-After header.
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
