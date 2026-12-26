using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that answers one HTTP method with the result of a function.
/// </summary>
// It throws as it is mapped if ASP.NET cannot fill the parameters of the function.
public sealed class HttpMethodRoute(string method, string pattern, Delegate answer) : RouteEnvelope(
    endpoints =>
    {
        // A group of its own holds this route alone, so the check builds no other one.
        var group = endpoints.MapGroup("");
        group.MapMethods(pattern, [method], answer);
        Verify(group, $"{method} {pattern}");
    }
)
{
    private static void Verify(IEndpointRouteBuilder endpoints, string route)
    {
        try
        {
            // ASP.NET looks at the parameters once the endpoints are read, by default at the first request.
            foreach (var source in endpoints.DataSources)
                _ = source.Endpoints;
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException($"The route {route} cannot be built. {exception.Message}", exception);
        }
    }
}
