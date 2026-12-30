using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck;

/// <summary>
/// Value taken from a request.
/// </summary>
public interface IRequestValue<T>
{
    /// <summary>
    /// The value, or the status that refuses the request.
    /// </summary>
    Task<OneOf<T, RefusedRequest>> Value(HttpContext request);

    /// <summary>
    /// Adds what the value needs to the given endpoint.
    /// </summary>
    void Configure(RouteHandlerBuilder endpoint);
}
