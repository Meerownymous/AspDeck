using AspDeck.Pipe;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that answers requests of one HTTP method on a path pattern.
/// </summary>
public sealed class HttpMethodRoute(
    string method,
    string pattern,
    Func<HttpContext, Task<HttpResponse>> contextAsResponse,
    bool needsAuthentication = false) :
    PipeEnvelope<IEndpointRouteBuilder>(
        new AsPipe<IEndpointRouteBuilder>(
            endpoints =>
            {
                Task<HttpResponse> Response(HttpContext context)
                {
                    Task<HttpResponse> response;
                    if (!needsAuthentication || context.User.Identity?.IsAuthenticated == true)
                        response = contextAsResponse(context);
                    else
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        response = Task.FromResult(context.Response);
                    }
                    return response;
                }

                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase))
                    endpoints.MapGet(pattern, 
                        async context => await Response(context));
                else if (method.Equals("DELETE", StringComparison.OrdinalIgnoreCase))
                    endpoints.MapDelete(pattern, 
                        async context => await Response(context));
                else if (method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    endpoints.MapPost(pattern, 
                        async context => await Response(context));
                else if (method.Equals("PATCH", StringComparison.OrdinalIgnoreCase))
                    endpoints.MapPatch(pattern, 
                        async context => await Response(context));
                else if (method.Equals("PUT", StringComparison.OrdinalIgnoreCase))
                    endpoints.MapPut(pattern, 
                        async context => await Response(context));
                return endpoints;
            })
    )
{ }