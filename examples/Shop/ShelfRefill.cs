using AspDeck.Ingredient;

namespace Shop;

/// <summary>
/// Refill of a shelf, every minute.
/// </summary>
public sealed class ShelfRefill(Action refill, TimeProvider clock) : IngredientEnvelope(
    new Cycle(
        "shelf refill",
        TimeSpan.FromMinutes(1),
        _ =>
        {
            refill();
            return Task.CompletedTask;
        },
        clock
    )
);
