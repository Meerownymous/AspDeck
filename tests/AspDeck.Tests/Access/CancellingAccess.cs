using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Slow access for everyone that cancels the given source at each call.
/// </summary>
public sealed class CancellingAccess(CancellationTokenSource cancellation) : AccessEnvelope(
    async (_, stop) =>
    {
        await cancellation.CancelAsync();
        await Task.Delay(5_000, stop);
        return true;
    },
    () => false
);
