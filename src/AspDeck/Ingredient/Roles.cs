namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that gives users the roles a function finds, in addition to those from their login.
/// </summary>
// It asks the function on every request to a route that needs a role. The app doesn't start if it has a second one.
public sealed class Roles(Func<User, CancellationToken, Task<string[]>> userAsRoles) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "roles of users",
        nameof(Roles),
        new RoleAddingIngredient(async request =>
            (
                await Task.WhenAll(
                    new LoggedInUsers(request)
                        .Take(1)
                        .Select(user => userAsRoles(user, request.RequestAborted))
                )
            ).SelectMany(roles => roles)
                .ToArray()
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
        Task.FromResult(userAsRoles(user))
    )
    { }
}
