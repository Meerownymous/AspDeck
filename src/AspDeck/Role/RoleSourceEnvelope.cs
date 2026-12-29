namespace AspDeck.Role;

/// <summary>
/// Role source that is made of the given function.
/// </summary>
public abstract class RoleSourceEnvelope(Func<User, CancellationToken, Task<string[]>> userAsRoles) : IRoleSource
{
    /// <summary>
    /// Role source that cannot be cancelled.
    /// </summary>
    public RoleSourceEnvelope(Func<User, Task<string[]>> userAsRoles) : this((user, _) => userAsRoles(user))
    { }

    /// <summary>
    /// Role source that behaves as the given object.
    /// </summary>
    public RoleSourceEnvelope(IRoleSource inner) : this(inner.Roles)
    { }

    public Task<string[]> Roles(User user, CancellationToken cancel = default) => userAsRoles(user, cancel);
}
