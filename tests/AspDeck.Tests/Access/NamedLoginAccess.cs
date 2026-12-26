using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for callers who logged in by the named login.
/// </summary>
public sealed class NamedLoginAccess(string loginName) : AccessEnvelope(caller =>
    caller.Identities.Any(identity => identity.AuthenticationType == loginName)
);
