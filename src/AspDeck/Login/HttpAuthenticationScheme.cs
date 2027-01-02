namespace AspDeck.Login;

/// <summary>
/// HTTP authentication scheme of a login, such as "basic" or "bearer".
/// </summary>
public sealed record HttpAuthenticationScheme(string LoginName, string Scheme);
