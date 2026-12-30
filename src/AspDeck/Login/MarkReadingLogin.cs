namespace AspDeck.Login;

/// <summary>
/// Login that recognizes a caller by their <see cref="LoginMark"/>.
/// </summary>
public sealed class MarkReadingLogin(string scheme, IRoute route) : LoginEnvelope(
    () => route,
    () => [scheme],
    caller =>
        caller.Identities.Any(identity =>
            new LoginMark(scheme)
                .Equals(identity.BootstrapContext)
        )
);
