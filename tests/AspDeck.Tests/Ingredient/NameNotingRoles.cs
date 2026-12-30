using System.Collections.Concurrent;
using AspDeck.Ingredient;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient that gives every user the same roles and notes each name it is asked about.
/// </summary>
public sealed class NameNotingRoles(ConcurrentQueue<string> names, params string[] roles) : IngredientEnvelope(
    new Roles(user =>
    {
        names.Enqueue(user.Name);
        return roles;
    })
);
