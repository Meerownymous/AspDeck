using System.Security.Claims;

namespace AspDeck.Access;

/// <summary>
/// Access that is made of the given functions.
/// </summary>
public abstract class AccessEnvelope(
    Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows,
    Func<bool> needsLogin,
    Func<bool> needsRole
) : IAccess
{
    /// <summary>
    /// Access that doesn't ask for a role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that needs a login but no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that can't be cancelled.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows, Func<bool> needsLogin, Func<bool> needsRole) : this(
        (caller, _) => allows(caller),
        needsLogin,
        needsRole
    )
    { }

    /// <summary>
    /// Access that can't be cancelled and doesn't ask for a role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that can't be cancelled and needs a login but no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that answers synchronously.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows, Func<bool> needsLogin, Func<bool> needsRole) : this(
        caller =>
            Task.FromResult(
                allows(caller)
            ),
        needsLogin,
        needsRole
    )
    { }

    /// <summary>
    /// Access that answers synchronously and doesn't ask for a role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that answers synchronously and needs a login but no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that behaves like the given object.
    /// </summary>
    public AccessEnvelope(IAccess inner) : this(inner.Allows, inner.NeedsLogin, inner.NeedsRole)
    { }

    public Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default) => allows(caller, cancel);

    public bool NeedsLogin() => needsLogin();

    public bool NeedsRole() => needsRole();
}
