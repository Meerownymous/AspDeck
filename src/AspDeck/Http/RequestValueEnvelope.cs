using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Value that is made of the given functions.
/// </summary>
public abstract class RequestValueEnvelope<T>(
    Func<HttpContext, Task<OneOf<T, RefusedRequest>>> requestAsValue,
    Action<RouteHandlerBuilder> configure
) : IRequestValue<T>
{
    /// <summary>
    /// Value that needs nothing from its endpoint.
    /// </summary>
    public RequestValueEnvelope(Func<HttpContext, OneOf<T, RefusedRequest>> requestAsValue) : this(
        request =>
            Task.FromResult(
                requestAsValue(request)
            ),
        _ => { }
    )
    { }

    /// <summary>
    /// Value that behaves like the given object.
    /// </summary>
    public RequestValueEnvelope(IRequestValue<T> inner) : this(inner.Value, inner.Configure)
    { }

    public Task<OneOf<T, RefusedRequest>> Value(HttpContext request) => requestAsValue(request);

    public void Configure(RouteHandlerBuilder endpoint) => configure(endpoint);
}
