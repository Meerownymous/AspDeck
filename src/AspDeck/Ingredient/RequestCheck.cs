using AspDeck.Login;
using AspDeck.Request;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 403 if a browser sends a change on behalf of another website.
/// </summary>
// It checks an app if browsers send its login along on their own, as a cookie or with Basic Auth, or if the app has
// AllowedRequests. Every GET, HEAD and OPTIONS request passes, and so does a request without browser headers. Requests from
// the websites in AllowedOrigins pass. If those websites may not send cookies, only their requests without a browser login
// pass.
public sealed class RequestCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.Login,
        app =>
        {
            var allowedRequests =
                app.Services
                    .GetKeyedServices<Func<HttpContext, Task<bool>>>(typeof(AllowedRequests))
                    .ToArray();
            if (allowedRequests.Length > 0 || HasCookieLogin(app.Services) || HasBasicAuth(app.Services))
                AddCheck(
                    app,
                    app.Services
                        .GetKeyedServices<string>(typeof(AllowedOrigins))
                        .ToArray(),
                    [.. new CookieSendingOrigins(app.Services)],
                    allowedRequests
                );
        }
    )
)
{
    private const string RELATION_HEADER = "Sec-Fetch-Site";

    private static bool HasCookieLogin(IServiceProvider services) =>
        services
            .GetRequiredService<IServiceProviderIsService>()
            .IsService(typeof(IPostConfigureOptions<CookieAuthenticationOptions>));

    private static bool HasBasicAuth(IServiceProvider services) =>
        services
            .GetServices<HttpAuthenticationScheme>()
            .Any(login => login.Scheme.Equals("basic", StringComparison.OrdinalIgnoreCase));

    private static void AddCheck(
        WebApplication app,
        string[] namedOrigins,
        string[] cookieSendingOrigins,
        Func<HttpContext, Task<bool>>[] allowedRequests
    ) =>
        app.Use(async (HttpContext request, RequestDelegate next) =>
            {
                if (
                    IsReading(request.Request.Method)
                    || IsFromOwnPage(request.Request)
                    || IsFromNamedWebsite(request.Request, namedOrigins, cookieSendingOrigins)
                    || await IsAllowed(request, allowedRequests)
                )
                    await next(request);
                else
                    Refuse(request);
            }
        );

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

    private static bool IsFromNamedWebsite(HttpRequest request, string[] namedOrigins, string[] cookieSendingOrigins) =>
        (MayCarryBrowserLogin(request) ? cookieSendingOrigins : namedOrigins)
            .Contains($"{request.Headers.Origin}");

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

    private static async Task<bool> IsAllowed(HttpContext request, Func<HttpContext, Task<bool>>[] allowedRequests) =>
        (await Task.WhenAll(
            allowedRequests.Select(allowed => allowed(request))
        )).Contains(true);

    private static void Refuse(HttpContext request)
    {
        request.Response.StatusCode = StatusCodes.Status403Forbidden;
        var log = request.RequestServices.GetRequiredService<ILogger<RequestCheck>>();
        if (RedactsLog(request.RequestServices))
            log.LogInformation(
                "The app refused {Method} {Route} of another website.",
                request.Request.Method,
                RoutePath(request)
            );
        else
            log.LogInformation(
                "The app refused {Method} {Path} of the origin \"{Origin}\".",
                request.Request.Method,
                request.Request.Path,
                $"{request.Request.Headers.Origin}"
            );
    }

    private static bool RedactsLog(IServiceProvider services) =>
        services
            .GetRequiredService<IServiceProviderIsKeyedService>()
            .IsKeyedService(typeof(ILoggerFactory), typeof(RedactedLog));

    private static string RoutePath(HttpContext request) =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<IRouteDiagnosticsMetadata>())
            .Select(metadata => metadata.Route)
            .LastOrDefault("a path without a route");
}
