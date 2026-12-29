namespace AspDeck.Role;

/// <summary>
/// Role source that is made of the given function.
/// </summary>
public abstract class RoleSourceEnvelope(Func<User, Task<string[]>> userAsRoles) : IRoleSource
{
    /// <summary>
    /// Role source that behaves as the given object.
    /// </summary>
    public RoleSourceEnvelope(IRoleSource inner) : this(inner.Roles)
    { }

    public Task<string[]> Roles(User user) => userAsRoles(user);
}
