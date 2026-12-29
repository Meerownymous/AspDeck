using AspDeck.Check;

namespace AspDeck.Tests.Check;

/// <summary>
/// Health check that waits until it is stopped, and then completes the given task.
/// </summary>
public sealed class WaitingHealthCheck(TaskCompletionSource stopped) : HealthCheckEnvelope(
    () => "database",
    async cancel =>
    {
        using var note = cancel.Register(() => stopped.TrySetResult());
        await stopped.Task;
        return true;
    }
);
