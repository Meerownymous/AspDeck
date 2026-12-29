using AspDeck.Role;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that gives users the roles of a source beside those of their login.
/// </summary>
// It asks the source at each request to a route that needs a role.
// An app does not start with a second one.
public sealed class Roles(IRoleSource source) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "roles of users",
        nameof(Roles),
        new AsIngredient(builder =>
            builder.Services.AddTransient<IPolicyEvaluator>(services =>
                new RoleAddingPolicyEvaluator(
                    source,
                    ActivatorUtilities.CreateInstance<PolicyEvaluator>(services)
                )
            )
        )
    )
)
{
    /// <summary>
    /// Roles that a cancellable function finds.
    /// </summary>
    public Roles(Func<User, CancellationToken, Task<string[]>> userAsRoles) : this(new AsRoleSource(userAsRoles))
    { }

    /// <summary>
    /// Roles that a function finds.
    /// </summary>
    public Roles(Func<User, Task<string[]>> userAsRoles) : this(new AsRoleSource(userAsRoles))
    { }

    /// <summary>
    /// Roles that a function finds at once.
    /// </summary>
    public Roles(Func<User, string[]> userAsRoles) : this(new AsRoleSource(userAsRoles))
    { }
}
