using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for callers who used the login with this name.
/// </summary>
public sealed class NamedLoginAccess(string loginName) : AccessEnvelope(caller =>
    caller.Identities.Any(identity => identity.AuthenticationType == loginName)
);
