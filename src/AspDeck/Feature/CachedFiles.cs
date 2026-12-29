using AspDeck.Request;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets a browser keep the files below a path for a span of time, without asking again.
/// </summary>
// Of two that fit a file, the last one counts.
// It throws as it is configured if the path does not begin with a slash, or if the span is below zero.
public sealed class CachedFiles(string path, TimeSpan span) : FeatureEnvelope<StaticFileOptions>((options, _) =>
    {
        var folder =
            new NormalizedPaths(path)
                .Single();
        var seconds = SecondsOrThrow(path, span);
        var inner = options.OnPrepareResponse;
        options.OnPrepareResponse = answer =>
        {
            inner(answer);
            if (answer.Context.Request.Path.StartsWithSegments(folder))
                answer.Context
                    .Response
                    .Headers
                    .CacheControl = $"max-age={seconds}";
        };
    }
)
{
    private static long SecondsOrThrow(string path, TimeSpan span) =>
        span >= TimeSpan.Zero
            ? (long)span.TotalSeconds
            : throw new InvalidOperationException(
                $"The {nameof(CachedFiles)} at {path} are kept for {span}. They need a span of zero at least."
            );
}
