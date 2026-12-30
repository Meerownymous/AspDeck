using AspDeck.Login;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that doesn't recognize any caller.
/// </summary>
public sealed class UnknowingLogin(ILogin inner) : LoginEnvelope(inner.Route, inner.Schemes, _ => false);
