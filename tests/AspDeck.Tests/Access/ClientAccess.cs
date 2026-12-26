using System.Security.Claims;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for the client with this id.
/// </summary>
public sealed class ClientAccess(string clientId) : AccessEnvelope(
    person => person.HasClaim(ClaimTypes.Name, clientId)
);
