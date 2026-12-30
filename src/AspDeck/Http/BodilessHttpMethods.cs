using System.Collections;

namespace AspDeck.Http;

/// <summary>
/// Those of the given HTTP methods that ASP.NET expects to come without a body, such as GET.
/// </summary>
public sealed class BodilessHttpMethods(IEnumerable<string> methods) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        methods
            .Where(method => method is "GET" or "DELETE" or "HEAD" or "OPTIONS" or "TRACE" or "CONNECT")
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
