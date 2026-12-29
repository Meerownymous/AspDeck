namespace AspDeck.Role;

/// <summary>
/// Role source made of a function.
/// </summary>
public sealed class AsRoleSource(
    Func<User, CancellationToken, Task<string[]>> userAsRoles
) : RoleSourceEnvelope(userAsRoles)
{
    /// <summary>
    /// Role source that cannot be cancelled.
    /// </summary>
    public AsRoleSource(Func<User, Task<string[]>> userAsRoles) : this((user, _) => userAsRoles(user))
    { }

    /// <summary>
    /// Role source that answers at once.
    /// </summary>
    public AsRoleSource(Func<User, string[]> userAsRoles) : this(user =>
        Task.FromResult(
            userAsRoles(user)
        )
    )
    { }
}
