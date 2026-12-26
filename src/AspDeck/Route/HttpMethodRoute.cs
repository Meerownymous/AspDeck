using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers one HTTP method with the result of a function.
/// </summary>
// It throws as it is mapped if ASP.NET cannot fill the parameters of the function.
public sealed class HttpMethodRoute(string method, string pattern, Delegate answer) : RouteEnvelope(
    endpoints =>
    {
        Verify(method, pattern, answer, endpoints.ServiceProvider);
        endpoints.MapMethods(pattern, [method], answer);
    }
)
{
    private static void Verify(string method, string pattern, Delegate answer, IServiceProvider services)
    {
        try
        {
            // ASP.NET itself looks at the parameters at the first request.
            RequestDelegateFactory.Create(
                answer,
                new RequestDelegateFactoryOptions
                {
                    ServiceProvider = services,
                    // ASP.NET reads no body for these unless the parameter asks for it.
                    DisableInferBodyFromParameters = method is
                        "GET" or "DELETE" or "HEAD" or "OPTIONS" or "TRACE" or "CONNECT"
                }
            );
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"The route {method} {pattern} cannot be built. {exception.Message}",
                exception
            );
        }
    }
}
