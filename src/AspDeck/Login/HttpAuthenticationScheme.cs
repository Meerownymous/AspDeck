namespace AspDeck.Login;

/// <summary>
/// HTTP authentication scheme of a login, such as "basic" or "bearer".
/// </summary>
// LoginName is the name that ASP.NET uses for the login.
public sealed record HttpAuthenticationScheme(string LoginName, string Scheme);
