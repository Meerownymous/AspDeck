namespace AspDeck.Login;

/// <summary>
/// HTTP authentication scheme of a login, such as "basic" or "bearer".
/// </summary>
// The login has the name that ASP.NET knows it by.
public sealed record HttpAuthenticationScheme(string LoginName, string Scheme);
