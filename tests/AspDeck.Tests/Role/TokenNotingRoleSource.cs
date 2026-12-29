using System.Collections.Concurrent;
using AspDeck.Role;

namespace AspDeck.Tests.Role;

/// <summary>
/// Role source that notes the token of each call.
/// </summary>
public sealed class TokenNotingRoleSource(
    ConcurrentQueue<CancellationToken> tokens,
    params string[] roles
) : RoleSourceEnvelope(
    (_, stop) =>
    {
        tokens.Enqueue(stop);
        return Task.FromResult(roles);
    }
);
