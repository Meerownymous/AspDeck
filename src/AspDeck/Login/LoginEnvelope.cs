using System.Security.Claims;

namespace AspDeck.Login;

/// <summary>
/// Login made of the given functions.
/// </summary>
public abstract class LoginEnvelope(
    Func<IRoute> route,
    Func<string[]> schemes,
    Func<ClaimsPrincipal, bool> knows
) : ILogin
{
    /// <summary>
    /// Login that behaves like the given one.
    /// </summary>
    public LoginEnvelope(ILogin inner) : this(inner.Route, inner.Schemes, inner.Knows)
    { }

    public IRoute Route() => route();

    public string[] Schemes() => schemes();

    public bool Knows(ClaimsPrincipal caller) => knows(caller);
}
