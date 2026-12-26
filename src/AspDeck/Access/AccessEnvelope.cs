using System.Security.Claims;

namespace AspDeck.Access;

/// <summary>
/// Access that is made of the given function.
/// </summary>
public abstract class AccessEnvelope(Func<ClaimsPrincipal, Task<bool>> allows) : IAccess
{
    /// <summary>
    /// Access that answers at once.
    /// </summary>
    public AccessEnvelope(Func<ClaimsPrincipal, bool> allows) : this(person =>
        Task.FromResult(
            allows(person)
        )
    )
    { }

    /// <summary>
    /// Access that behaves as the given object.
    /// </summary>
    public AccessEnvelope(IAccess inner) : this(inner.Allows)
    { }

    public Task<bool> Allows(ClaimsPrincipal person) => allows(person);
}
