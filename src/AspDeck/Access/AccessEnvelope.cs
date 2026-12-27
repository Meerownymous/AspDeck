using System.Security.Claims;

namespace AspDeck.Access;

/// <summary>
/// Access that is made of the given functions.
/// </summary>
public abstract class AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows, Func<bool> needsLogin) : IAccess
{
    /// <summary>
    /// Access that needs a login.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that answers at once.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows, Func<bool> needsLogin) : this(
        caller =>
            Task.FromResult(
                allows(caller)
            ),
        needsLogin
    )
    { }

    /// <summary>
    /// Access that answers at once and needs a login.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows) : this(allows, () => true)
    { }

    /// <summary>
    /// Access that behaves as the given object.
    /// </summary>
    public AccessEnvelope(IAccess inner) : this(inner.Allows, inner.NeedsLogin)
    { }

    public Task<bool> Allows(ClaimsPrincipal caller) => allows(caller);

    public bool NeedsLogin() => needsLogin();
}
