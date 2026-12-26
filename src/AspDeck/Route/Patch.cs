using AspDeck.Pipe;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PATCH requests on a path pattern.
/// </summary>
public sealed class Patch(
    string pattern,
    Func<HttpContext, Task<HttpResponse>> contextAsResponse,
    bool needsAuthentication = false
) :
    PipeEnvelope<IEndpointRouteBuilder>(
        new HttpMethodRoute("PATCH", pattern, contextAsResponse, needsAuthentication)
    )
{
    /// <summary>
    /// Route made of a function that answers at once.
    /// </summary>
    public Patch(
        string pattern,
        Func<HttpContext, HttpResponse> contextAsResponse,
        bool needsAuthentication = false) : this(
        pattern, context => Task.FromResult(contextAsResponse(context)), needsAuthentication
    )
    {
        
    }
}