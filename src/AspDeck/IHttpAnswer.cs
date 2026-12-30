using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Answer to an HTTP request.
/// </summary>
public interface IHttpAnswer
{
    /// <summary>
    /// Function that creates the response from values of the request.
    /// </summary>
    Delegate Function();

    /// <summary>
    /// Adds what the answer needs to the given endpoint.
    /// </summary>
    void Configure(RouteHandlerBuilder endpoint);
}
