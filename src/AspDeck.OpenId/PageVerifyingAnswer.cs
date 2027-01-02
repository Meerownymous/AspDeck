using AspDeck.Http;
using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AspDeck.OpenId;

/// <summary>
/// Answer made of a function that gets the page to go back to.
/// </summary>
// The page comes from returnUrl. It has to belong to the app, or to a website in AllowedOrigins that may send cookies. Any
// other page becomes /.
public sealed class PageVerifyingAnswer(Func<HttpContext, string, Task> answer) : HttpAnswerEnvelope(
    () =>
        (HttpContext request, string returnUrl = "/") =>
            answer(
                request,
                PageUrl(
                    new CookieSendingOrigins(request.RequestServices),
                    returnUrl
                )
            ),
    _ => { }
)
{
    private static string PageUrl(IEnumerable<string> origins, string url) =>
        origins
            .Where(origin => IsPageOf(origin, url))
            .Select(origin => $"{origin}{PathWithQuery(url)}")
            .FirstOrDefault(LocalUrl(url));

    private static bool IsPageOf(string origin, string url) =>
        url.Any(letter => char.IsControl(letter) || letter == '\\') is false
        && Uri.TryCreate(url, UriKind.Absolute, out var page)
        && page.UserInfo.Length == 0
        && OriginParts(page) == OriginParts(new Uri(origin));

    private static (string, string, int) OriginParts(Uri url) => (url.Scheme, url.IdnHost, url.Port);

    private static string PathWithQuery(string url) =>
        new Uri(url)
            .GetComponents(UriComponents.PathAndQuery | UriComponents.Fragment, UriFormat.UriEscaped);

    private static string LocalUrl(string url) =>
        url.StartsWith('/') && RedirectHttpResult.IsLocalUrl(url)
            ? Encoded(url)
            : "/";

    private static string Encoded(string url) =>
        new Uri(url, UriKind.Relative)
            .GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);
}
