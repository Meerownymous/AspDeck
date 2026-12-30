using System.Collections;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace AspDeck.Request;

/// <summary>
/// Origins the way a browser writes them, made from names such as https://Shop.example:443/.
/// </summary>
// It throws if a name isn't an origin, for example because it has a path or a *, or lacks http or https.
public sealed class NormalizedOrigins(params string[] names) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        names
            .Select(OriginOrThrow)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static string OriginOrThrow(string name) =>
        Uri.TryCreate(name, UriKind.Absolute, out var url) && IsOrigin(url)
            ? BrowserSpelling(url)
            : throw new InvalidOperationException(
                $"\"{name}\" is no origin of a website. "
                + "It needs a scheme, a host and no path, such as https://shop.example or http://localhost:3000."
            );

    private static string BrowserSpelling(Uri url) =>
        new CorsPolicyBuilder(
            url.GetLeftPart(UriPartial.Authority)
        ).Build()
            .Origins[0];

    private static bool IsOrigin(Uri url) =>
        (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
        && url.HostNameType is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6
        && url.Host.Contains('*') is false
        && url.UserInfo.Length == 0
        && url.PathAndQuery == "/"
        && url.Fragment.Length == 0;
}
