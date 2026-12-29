using System.Collections.Concurrent;
using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Access for everyone that notes the token of each call.
/// </summary>
public sealed class TokenNotingAccess(ConcurrentQueue<CancellationToken> tokens) : AccessEnvelope(
    (_, cancel) =>
    {
        tokens.Enqueue(cancel);
        return Task.FromResult(true);
    },
    () => false
);
