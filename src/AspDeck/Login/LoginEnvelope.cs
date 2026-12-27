using System.Security.Claims;

namespace AspDeck.Login;

/// <summary>
/// Login that is made of the given functions.
/// </summary>
public abstract class LoginEnvelope(
    Func<IIngredient> ingredient,
    Func<string[]> schemes,
    Func<ClaimsPrincipal, bool> knows
) : ILogin
{
    /// <summary>
    /// Login that behaves as the given object.
    /// </summary>
    public LoginEnvelope(ILogin inner) : this(inner.Ingredient, inner.Schemes, inner.Knows)
    { }

    public IIngredient Ingredient() => ingredient();

    public string[] Schemes() => schemes();

    public bool Knows(ClaimsPrincipal caller) => knows(caller);
}
