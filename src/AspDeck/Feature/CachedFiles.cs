using AspDeck.Request;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets a browser keep the files below a path for some time without asking again.
/// </summary>
// If two of these features match a file, the last one wins. It throws during configuration if the path doesn't begin with
// a slash, if the files are somewhere else, or if the span is below zero.
public sealed class CachedFiles(string path, TimeSpan span) : FeatureEnvelope<StaticFileOptions>((options, _) =>
    {
        var folder =
            new NormalizedPaths(path)
                .Single();
        if (folder.StartsWithSegments(options.RequestPath) is false && options.RequestPath.StartsWithSegments(folder) is false)
            throw new InvalidOperationException(
                $"The {nameof(CachedFiles)} at {path} match no file, because the files are below {options.RequestPath}."
            );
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
