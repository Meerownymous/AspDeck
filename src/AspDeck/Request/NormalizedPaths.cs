using System.Collections;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Request;

/// <summary>
/// Paths without a slash at the end, made from names such as /assets/.
/// </summary>
public sealed class NormalizedPaths(params string[] names) : IEnumerable<PathString>
{
    public IEnumerator<PathString> GetEnumerator() =>
        names
            .Select(PathOrThrow)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static PathString PathOrThrow(string name) =>
        IsPlain(name)
            ? new PathString(name.TrimEnd('/'))
            : throw new InvalidOperationException(
                $"\"{name}\" is no path. It begins with a slash and is written as people read it, "
                + "without a *, a { or a %, such as /assets or /my files."
            );

    private static bool IsPlain(string name) =>
        name.StartsWith('/')
        && name.Contains("//") is false
        && name.IndexOfAny(['*', '{', '}', '?', '#', '%', '\\']) < 0;
}
