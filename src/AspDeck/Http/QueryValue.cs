using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using OneOf;
using OneOf.Types;

namespace AspDeck.Http;

/// <summary>
/// Value from the query of a request, or the fallback if the query doesn't have it.
/// </summary>
// If the value can't be read, the request is refused with 400, just like for a function that takes the same value.
public sealed class QueryValue<T>(string name, OneOf<T, None> fallback) : RequestValueEnvelope<T>(
    new FallbackQueryValue(
        name,
        fallback,
        new ParameterRequestValue<T>(
            keep => ([FromQuery] T value, HttpContext request) => keep(request, value),
            (endpoint, _) => Describe(name, fallback, endpoint)
        )
    )
)
    where T : notnull, IParsable<T>
{
    /// <summary>
    /// Value that refuses the request with 400 if the query doesn't have it.
    /// </summary>
    public QueryValue(string name) : this(name, new None())
    { }

    private static void Describe(string name, OneOf<T, None> fallback, EndpointBuilder endpoint)
    {
        var valueAsParameter = (T value) => value;
        endpoint.Metadata.Add(
            new NamedBindingMetadata(
                name,
                new RuledParameter(
                    valueAsParameter.Method.GetParameters()[0],
                    fallback.Match<object[]>(
                        value => [value],
                        _ => []
                    )
                )
            )
        );
        if (
            endpoint.Metadata
                .OfType<IProducesResponseTypeMetadata>()
                .All(answer => answer.StatusCode != StatusCodes.Status400BadRequest)
        )
            endpoint.Metadata.Add(new ProducesResponseTypeMetadata(StatusCodes.Status400BadRequest, typeof(void)));
    }

    private sealed class FallbackQueryValue(
        string name,
        OneOf<T, None> fallback,
        IRequestValue<T> inner
    ) : RequestValueEnvelope<T>(
        request =>
            request.Request.Query.ContainsKey(name)
                ? inner.Value(WithValue(name, request))
                : fallback.Match(
                    value => Task.FromResult<OneOf<T, RefusedRequest>>(value),
                    _ =>
                        inner.Value(WithValue(name, request))
                ),
        inner.Configure
    )
    {
        private static HttpContext WithValue(string name, HttpContext request)
        {
            var features = new FeatureCollection(request.Features);
            features.Set<IQueryFeature>(
                new QueryFeature(
                    new QueryCollection(
                        request.Request.Query
                            .Where(value => value.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
                            .ToDictionary(_ => "value", value => value.Value)
                    )
                )
            );
            return new DefaultHttpContext(features) { RequestServices = request.RequestServices };
        }
    }
}
