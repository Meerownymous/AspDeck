using AspDeck.Role;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that gives users the roles a function finds, in addition to those from their login.
/// </summary>
// It asks the function on every request to a route that needs a role. The app doesn't start if it has a second one.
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
    /// Roles that a synchronous function finds.
    /// </summary>
    public Roles(Func<User, string[]> userAsRoles) : this(user =>
        Task.FromResult(
            userAsRoles(user)
        )
    )
    { }
}
