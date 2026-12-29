using AspDeck.Role;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that gives users the roles a function finds, beside those of their login.
/// </summary>
// It asks the function at each request to a route that needs a role.
// An app does not start with a second one.
public sealed class Roles(Func<User, CancellationToken, Task<string[]>> userAsRoles) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "roles of users",
        nameof(Roles),
        new AsIngredient(builder =>
            builder.Services.AddTransient<IPolicyEvaluator>(services =>
                new RoleAddingPolicyEvaluator(
                    userAsRoles,
                    ActivatorUtilities.CreateInstance<PolicyEvaluator>(services)
                )
            )
        )
    )
)
{
    /// <summary>
    /// Roles that a function finds.
    /// </summary>
    public Roles(Func<User, Task<string[]>> userAsRoles) : this((user, _) => userAsRoles(user))
    { }

    /// <summary>
    /// Roles that a function finds at once.
    /// </summary>
    public Roles(Func<User, string[]> userAsRoles) : this(user =>
        Task.FromResult(
            userAsRoles(user)
        )
    )
    { }
}
