using Microsoft.AspNetCore.Http;

namespace AspDeck.Request;

/// <summary>
/// Request rule that refuses changes a browser sends for another website.
/// </summary>
// Every GET, HEAD and OPTIONS passes, also one that changes something.
// A request without the headers of a browser passes too.
// A page on another subdomain or port counts as another website.
public sealed class SameOriginRule() : RequestRuleEnvelope(
    new AsRequestRule(request =>
        IsReading(request.Request.Method) || IsFromOwnPage(request.Request)
    )
)
{
    private const string RELATION_HEADER = "Sec-Fetch-Site";

    private static bool IsReading(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool IsFromOwnPage(HttpRequest request)
    {
        var relation = $"{request.Headers[RELATION_HEADER]}";
        return
            relation.Length > 0
                ? relation is "same-origin" or "none"
                : IsOwnOrigin($"{request.Headers.Origin}", request.Host);
    }

    private static bool IsOwnOrigin(string origin, HostString host) =>
        origin.Length == 0
        || (
            Uri.TryCreate(origin, UriKind.Absolute, out var sender)
            && Uri.TryCreate($"{sender.Scheme}://{host}", UriKind.Absolute, out var app)
            && sender.Authority == app.Authority
        );
}
