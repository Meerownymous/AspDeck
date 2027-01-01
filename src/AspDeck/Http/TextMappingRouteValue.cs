using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Http;

/// <summary>
/// Value from a placeholder in the path, read after the function has converted its text.
/// </summary>
// For an enum, this also accepts a number that has no name. RouteEnum refuses it. If the path doesn't have the placeholder,
// it throws when its endpoint is built.
public sealed class TextMappingRouteValue<T>(
    string name,
    Func<string, string> textAsReadableText
) : RequestValueEnvelope<T>(
    new MappedRouteValue(
        name,
        textAsReadableText,
        new ParameterRequestValue<T>(
            keep => ([FromRoute] T value, HttpContext request) => keep(request, value),
            (endpoint, _) =>
            {
                RefuseMissingPlaceholder(name, endpoint);
                Describe(name, endpoint);
            }
        )
    )
)
    where T : notnull
{
    private static void RefuseMissingPlaceholder(string name, EndpointBuilder endpoint)
    {
        if (
            Placeholders(endpoint)
                .All(placeholder => IsNamed(placeholder, name) is false)
        )
            throw new InvalidOperationException($"Its path has no placeholder {{{name}}}.");
    }

    private static IEnumerable<string> Placeholders(EndpointBuilder endpoint) =>
        endpoint is RouteEndpointBuilder { RoutePattern: var path }
            ? path.Parameters.Select(placeholder => placeholder.Name)
            : [];

    private static bool IsNamed(string placeholder, string name) =>
        placeholder.Equals(name, StringComparison.OrdinalIgnoreCase);

    private static void Describe(string name, EndpointBuilder endpoint)
    {
        var valueAsParameter = (T value) => value;
        endpoint.Metadata.Add(
            new PathParameterMetadata(
                name,
                valueAsParameter.Method.GetParameters()[0]
            )
        );
        if (
            endpoint.Metadata
                .OfType<IProducesResponseTypeMetadata>()
                .All(answer => answer.StatusCode != StatusCodes.Status400BadRequest)
        )
            endpoint.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status400BadRequest, typeof(void)));
    }

    private sealed class MappedRouteValue(
        string name,
        Func<string, string> textAsReadableText,
        IRequestValue<T> inner
    ) : RequestValueEnvelope<T>(
        request =>
            inner.Value(WithValue(name, textAsReadableText, request)),
        inner.Configure
    )
    {
        private static HttpContext WithValue(
            string name,
            Func<string, string> textAsReadableText,
            HttpContext request
        )
        {
            var features = new FeatureCollection(request.Features);
            features.Set<IRouteValuesFeature>(
                new RouteValuesFeature
                {
                    RouteValues =
                        new RouteValueDictionary
                        {
                            ["value"] =
                                request.Request.RouteValues[name] is { } text
                                    ? textAsReadableText($"{text}")
                                    : request.Request.RouteValues[name]
                        }
                }
            );
            return new DefaultHttpContext(features) { RequestServices = request.RequestServices };
        }
    }

    private sealed class PathParameterMetadata(string name, ParameterInfo parameter) : IParameterBindingMetadata
    {
        public string Name => name;

        public bool HasTryParse => true;

        public bool HasBindAsync => false;

        public ParameterInfo ParameterInfo => parameter;

        public bool IsOptional => false;
    }
}
