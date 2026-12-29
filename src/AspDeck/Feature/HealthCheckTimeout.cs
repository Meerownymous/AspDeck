using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Feature;

/// <summary>
/// Feature that says how long a health check may take.
/// </summary>
// An app does not start with a span of zero, below zero or above 49 days.
public sealed class HealthCheckTimeout(TimeSpan span) : FeatureEnvelope<HealthCheckRegistration>(
    (check, _) => check.Timeout = SpanOrThrow(span)
)
{
    private const int MAX_DAYS = 49;

    private static TimeSpan SpanOrThrow(TimeSpan span) =>
        span > TimeSpan.Zero && span <= TimeSpan.FromDays(MAX_DAYS)
            ? span
            : throw new InvalidOperationException(
                $"A health check cannot take {span}. "
                + $"The {nameof(HealthCheckTimeout)} needs a time above zero and up to {MAX_DAYS} days."
            );
}
