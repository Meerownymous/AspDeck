using AspDeck.Pipe;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that changes nothing.
/// </summary>
public sealed class EmptyIngredient() : IngredientEnvelope(
    new AsIngredient(
        new EmptyPipe<WebApplicationBuilder>(),
        new EmptyPipe<WebApplication>()
    )    
)
{ }