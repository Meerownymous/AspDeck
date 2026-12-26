using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for people who logged in by the named login.
/// </summary>
public sealed class NamedLoginAccess(string loginName) : AccessEnvelope(person =>
    person.Identities.Any(identity => identity.AuthenticationType == loginName)
);
