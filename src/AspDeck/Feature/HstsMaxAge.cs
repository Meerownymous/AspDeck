using Microsoft.AspNetCore.HttpsPolicy;

namespace AspDeck.Feature;

/// <summary>
/// Feature that says how long a browser sticks to HTTPS.
/// </summary>
// A span of zero lets a browser go back to HTTP. The app doesn't start with any other span below one second.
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
