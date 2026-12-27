using AspDeck.Login;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that knows no caller.
/// </summary>
public sealed class UnknowingLogin(ILogin inner) : LoginEnvelope(inner.Ingredient, inner.Schemes, _ => false);
