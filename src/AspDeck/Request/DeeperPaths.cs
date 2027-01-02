using System.Collections;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Request;

/// <summary>
/// Paths that are below the given one.
/// </summary>
// Each path comes without a slash at the end, as from NormalizedPaths.
public sealed class DeeperPaths(PathString path, IEnumerable<PathString> all) : IEnumerable<PathString>
{
    public IEnumerator<PathString> GetEnumerator() =>
        all.Where(other => other != path && other.StartsWithSegments(path))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
