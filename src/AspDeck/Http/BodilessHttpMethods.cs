using System.Collections;

namespace AspDeck.Http;

/// <summary>
/// HTTP methods among the given ones that ASP.NET expects to have no body, such as GET.
/// </summary>
public sealed class BodilessHttpMethods(IEnumerable<string> methods) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        methods
            .Where(method => method is "GET" or "DELETE" or "HEAD" or "OPTIONS" or "TRACE" or "CONNECT")
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
