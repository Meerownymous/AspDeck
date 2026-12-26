using System.Runtime.ExceptionServices;

namespace AspDeck.Ingredient;

/// <summary>
/// Several ingredients as one, in the given order at each place.
/// </summary>
// If one fails to add its services, the others still add theirs before the exception goes on.
public sealed class JoinedIngredient(params IIngredient[] ingredients) : IngredientEnvelope(
    builder =>
    {
        var failures = new List<Exception>();
        foreach (var ingredient in ingredients)
            try
            {
                ingredient.Configure(builder);
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        if (failures.Count == 1)
            ExceptionDispatchInfo.Throw(failures[0]);
        if (failures.Count > 1)
            throw new AggregateException(failures);
    },
    (app, place) =>
    {
        foreach (var ingredient in ingredients)
            ingredient.Configure(app, place);
    }
);
