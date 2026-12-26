using AspDeck.Pipe;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that answers GET requests on a path pattern.
/// </summary>
public sealed class Get(
    string pattern,
    Func<HttpContext, Task<HttpResponse>> contextAsResponse,
    bool needsAuthentication = false
) :
    PipeEnvelope<IEndpointRouteBuilder>(
        new HttpMethodRoute("GET", pattern, contextAsResponse, needsAuthentication)
    )
{
    /// <summary>
    /// Route made of a function without a task.
    /// </summary>
    public Get(
        string pattern,
        Func<HttpContext, HttpResponse> contextAsResponse,
        bool needsAuthentication = false) : this(
        pattern, context => Task.FromResult(contextAsResponse(context)), needsAuthentication
    )
    {
        
    }
}