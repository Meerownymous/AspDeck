using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace AspDeck.Request;

/// <summary>
/// Request rule that also allows the named websites each request to which a browser added no login.
/// </summary>
// A browser may add a cookie to any request, and a typed password to a plain POST as a form sends it.
// Such a request passes by the given rule alone.
// A name is an origin, such as https://shop.example. It throws if a name is no origin.
public sealed class LoginlessRequestAllowingRule(IRequestRule inner, params string[] origins) : RequestRuleEnvelope(
    new LoginDependentRule(
        inner,
        new OriginAllowingRule(inner, origins)
    )
)
{
    private sealed class LoginDependentRule(IRequestRule withLogin, IRequestRule withoutLogin) : RequestRuleEnvelope(
        request =>
            MayCarryBrowserLogin(request.Request)
                ? withLogin.Allows(request)
                : withoutLogin.Allows(request)
    );

    private static bool MayCarryBrowserLogin(HttpRequest request) =>
        request.Headers.Cookie.Count > 0
        || (request.Headers.Authorization.Count > 0 && IsPlainPost(request));

    private static bool IsPlainPost(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        && (
            MediaTypeHeaderValue.TryParse(request.ContentType, out var media) is false
            || $"{media.MediaType}".ToLowerInvariant()
                is "application/x-www-form-urlencoded" or "multipart/form-data" or "text/plain"
        );
}
