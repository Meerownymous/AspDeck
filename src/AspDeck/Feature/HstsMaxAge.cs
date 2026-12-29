using Microsoft.AspNetCore.HttpsPolicy;

namespace AspDeck.Feature;

/// <summary>
/// Feature that says how long a browser stays with HTTPS.
/// </summary>
// A span of zero lets a browser go back to HTTP.
// An app does not start with another span below a second.
public sealed class HstsMaxAge(TimeSpan span) : FeatureEnvelope<HstsOptions>(
    (options, _) => options.MaxAge = SpanOrThrow(span)
)
{
    private static TimeSpan SpanOrThrow(TimeSpan span) =>
        span == TimeSpan.Zero || span >= TimeSpan.FromSeconds(1)
            ? span
            : throw new InvalidOperationException(
                $"A browser cannot stay with HTTPS for {span}. "
                + $"The {nameof(HstsMaxAge)} needs a second at least, or zero to let it go back to HTTP."
            );
}
