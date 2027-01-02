using AspDeck.Feature;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Feature that sends users back to the callback routes of a login.
/// </summary>
// It throws if one of the four routes of the login is missing, is there twice, or answers the wrong method. It also throws
// if the path of one has a value in braces, or if another route has the path of a callback. Each message shows the route to
// write.
public sealed class CallbackPaths(
    string scheme,
    string loginName,
    IReadOnlyList<RouteEndpoint> routes
) : FeatureEnvelope<OpenIdConnectOptions>((options, _) =>
    {
        var start = loginName.Length > 0 ? $"/{loginName}" : "";
        CheckedPath(new Line(scheme, "GET", $"{start}/login", nameof(LoginAnswer)), ["GET"], routes);
        CheckedPath(new Line(scheme, "POST", $"{start}/logout", nameof(LogoutAnswer)), ["POST"], routes);
        options.CallbackPath =
            UnsharedPath(
                new Line(
                    scheme,
                    CallbackMethod(options.ResponseMode, scheme),
                    $"{start}/login/callback",
                    nameof(LoginCallbackAnswer)
                ),
                ["GET", "POST"],
                routes
            );
        options.SignedOutCallbackPath =
            UnsharedPath(
                new Line(scheme, "GET", $"{start}/logout/callback", nameof(LogoutCallbackAnswer)),
                ["GET"],
                routes
            );
    }
)
{
    private sealed record Line(string Scheme, string Method, string Path, string AnswerName);

    private static string CallbackMethod(string responseMode, string scheme) =>
        responseMode switch
        {
            OpenIdConnectResponseMode.FormPost => "POST",
            OpenIdConnectResponseMode.Query => "GET",
            _ => throw new InvalidOperationException(
                $"The response mode \"{responseMode}\" of the login {scheme} never reaches the app. "
                + "Use form_post or query."
            )
        };

    private static string UnsharedPath(Line line, string[] allowedMethods, IReadOnlyList<RouteEndpoint> routes)
    {
        var path = CheckedPath(line, allowedMethods, routes);
        if (
            routes
                .Where(route => IsPart(route, line) is false)
                .Select(Path)
                .Contains(path, StringComparer.OrdinalIgnoreCase)
        )
            throw Refusal(line, $"another route has the path {path} of its {line.AnswerName}");
        return path;
    }

    private static string CheckedPath(Line line, string[] allowedMethods, IReadOnlyList<RouteEndpoint> routes)
    {
        var parts =
            routes
                .Where(route => IsPart(route, line))
                .ToArray();
        var paths =
            parts
                .Select(Path)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        var methods =
            parts
                .SelectMany(Methods)
                .ToArray();
        if (paths.Length == 0)
            throw Refusal(line, $"no route has its {line.AnswerName}");
        if (paths.Length > 1)
            throw Refusal(line, $"its {line.AnswerName} has several paths: {string.Join(", ", paths)}");
        if (paths[0] == "/" || paths[0].Contains('{'))
            throw Refusal(line, $"its {line.AnswerName} can't have the path {paths[0]}");
        if (methods.Contains(line.Method) is false || HasOther(methods, allowedMethods))
            throw Refusal(
                line,
                $"its {line.AnswerName} at {paths[0]} answers {string.Join(", ", methods)} instead of {line.Method}"
            );
        return paths[0];
    }

    private static bool HasOther(string[] methods, string[] allowedMethods) =>
        methods
            .Except(allowedMethods)
            .Any();

    private static bool IsPart(RouteEndpoint route, Line line) =>
        route.Metadata
            .OfType<LoginPart>()
            .Contains(new LoginPart(line.Scheme, line.AnswerName));

    private static string Path(RouteEndpoint route) =>
        "/" + $"{route.RoutePattern.RawText}".Trim('/');

    private static IEnumerable<string> Methods(RouteEndpoint route) =>
        route.Metadata
            .OfType<IHttpMethodMetadata>()
            .SelectMany(metadata => metadata.HttpMethods);

    private static InvalidOperationException Refusal(Line line, string reason) =>
        new(
            $"Nobody could use the login {line.Scheme}, for {reason}. Write it once, outside of every Closed: "
            + $"new {(line.Method == "GET" ? "Get" : "Post")}(\"{line.Path}\", new {line.AnswerName}(login))."
        );
}
