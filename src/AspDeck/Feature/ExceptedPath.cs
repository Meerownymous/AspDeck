using AspDeck.Request;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Feature;

/// <summary>
/// Feature that answers unknown paths below the given one with a result.
/// </summary>
// The same result answers every request, so a stream doesn't work here. If the path doesn't begin with a slash, it throws
// during configuration.
public sealed class ExceptedPath(
    string path,
    IResult answer
) : FeatureEnvelope<IList<(PathString Path, IResult Answer)>>((exceptions, _) =>
    {
        foreach (var folder in new NormalizedPaths(path))
            exceptions.Add((folder, answer));
    }
)
{
    /// <summary>
    /// Excepted path that answers 404.
    /// </summary>
    public ExceptedPath(string path) : this(path, Results.NotFound())
    { }
}
