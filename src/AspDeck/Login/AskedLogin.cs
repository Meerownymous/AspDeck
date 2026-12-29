namespace AspDeck.Login;

/// <summary>
/// Login of one group of routes, told apart from the same login of another group.
/// </summary>
public sealed class AskedLogin(ILogin inner) : LoginEnvelope(inner);
