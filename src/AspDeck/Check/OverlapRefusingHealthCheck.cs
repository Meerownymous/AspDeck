using System.Runtime.CompilerServices;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Check;

/// <summary>
/// Health check that fails right away while an earlier run is still hanging.
/// </summary>
// If a caller cancels, they stop waiting right away, even if the run ignores the signal or blocks its thread.
public sealed class OverlapRefusingHealthCheck : HealthCheckEnvelope
{
    /// <summary>
    /// Health check that never runs twice at the same time.
    /// </summary>
    public OverlapRefusingHealthCheck(IHealthCheck inner) : this(inner, new StrongBox<int>())
    { }

    private OverlapRefusingHealthCheck(IHealthCheck inner, StrongBox<int> runs) : base((context, cancel) =>
        Interlocked.Exchange(ref runs.Value, 1) == 0
            ? Task
                .Run(() => ResultAtEnd(inner, runs, context, cancel), CancellationToken.None)
                .WaitAsync(cancel)
            : Task.FromResult(
                new HealthCheckResult(context.Registration.FailureStatus, "An earlier run of the check still hangs.")
            )
    )
    { }

    private static async Task<HealthCheckResult> ResultAtEnd(
        IHealthCheck inner,
        StrongBox<int> runs,
        HealthCheckContext context,
        CancellationToken cancel
    )
    {
        try
        {
            return await inner.CheckHealthAsync(context, cancel);
        }
        finally
        {
            Volatile.Write(ref runs.Value, 0);
        }
    }
}
