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
    /// Access that asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that needs a login and asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that cannot be cancelled.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows, Func<bool> needsLogin, Func<bool> needsRole) : this(
        (caller, _) => allows(caller),
        needsLogin,
        needsRole
    )
    { }

    /// <summary>
    /// Access that cannot be cancelled and asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that cannot be cancelled, needs a login and asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that answers at once.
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
    /// Access that answers at once and asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows, Func<bool> needsLogin) : this(
        allows,
        needsLogin,
        () => false
    )
    { }

    /// <summary>
    /// Access that answers at once, needs a login and asks for no role.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that behaves as the given object.
    /// </summary>
    public AccessEnvelope(IAccess inner) : this(inner.Allows, inner.NeedsLogin, inner.NeedsRole)
    { }

    public Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default) => allows(caller, cancel);

    public bool NeedsLogin() => needsLogin();

    public bool NeedsRole() => needsRole();
}
