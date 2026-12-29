using System.Collections.Concurrent;
using AspDeck.Ingredient;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Given roles for each user, whose name it notes when asked.
/// </summary>
public sealed class NameNotingRoles(ConcurrentQueue<string> names, params string[] roles) : IngredientEnvelope(
    new Roles(user =>
    {
        names.Enqueue(user.Name);
        return roles;
    })
);
