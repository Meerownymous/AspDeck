using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that throws if ASP.NET cannot build a route, or if two routes answer the path of a login.
/// </summary>
// It checks the path of every PathOwner. In an app without Routes it never throws.
public sealed class RouteCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.Routes,
        app =>
        {
            foreach (var complete in app.Services.GetKeyedServices<CancellationTokenSource>(typeof(RouteCheck)))
            {
                complete.Cancel();
                var routes = Routes(app);
                RefuseOwnedPath(routes);
                app.Services
                    .GetRequiredKeyedService<TaskCompletionSource<RouteEndpoint[]>>(typeof(RouteCheck))
                    .SetResult(routes);
            }
        }
    )
)
{
    private static RouteEndpoint[] Routes(IEndpointRouteBuilder endpoints) =>
        endpoints.DataSources
            .SelectMany(source => new FaultNamingDataSource(source, endpoints.ServiceProvider).Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();

    private sealed record Call(string Method, string Path, int Order);

    private static void RefuseOwnedPath(RouteEndpoint[] endpoints)
    {
        var ownersByCall =
            endpoints
                .SelectMany(endpoint =>
                    endpoint.Metadata
                        .OfType<PathOwner>()
                        .SelectMany(_ => Calls(endpoint), (owner, call) => (Call: call, Owner: owner))
                ).GroupBy(owned => owned.Call, owned => owned.Owner)
                .ToDictionary(owners => owners.Key, owners => owners.First());
        foreach (
            var call in
            endpoints
                .SelectMany(Calls)
                .Where(ownersByCall.ContainsKey)
                .GroupBy(call => call)
                .Where(calls => calls.Count() > 1)
                .Select(calls => calls.Key)
        )
            throw new InvalidOperationException(
                $"The route {call.Method} {call.Path} belongs to {ownersByCall[call].Name}, "
                + "and another route has the same path. Name another path for one of them."
            );
    }

    private static IEnumerable<Call> Calls(RouteEndpoint endpoint) =>
        endpoint.Metadata
            .OfType<IHttpMethodMetadata>()
            .Where(_ => IsForEveryHost(endpoint.Metadata))
            .SelectMany(metadata => metadata.HttpMethods)
            .Select(method =>
                new Call(
                    method,
                    $"/{endpoint.RoutePattern.RawText}"
                        .Replace("//", "/")
                        .TrimEnd('/')
                        .ToLowerInvariant(),
                    endpoint.Order
                )
            );

    private static bool IsForEveryHost(IEnumerable<object> metadata) =>
        metadata
            .OfType<IHostMetadata>()
            .All(host => host.Hosts.Count == 0);
}
