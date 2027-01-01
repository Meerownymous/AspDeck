using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Http;

/// <summary>
/// Endpoints that name the faulty route if ASP.NET can't build one.
/// </summary>
public sealed class FaultNamingDataSource(
    EndpointDataSource inner,
    IServiceProvider services
) : EndpointDataSource, IDisposable
{
    public override IReadOnlyList<Endpoint> Endpoints => EndpointsWithReadablePaths(inner, services);

    public override IChangeToken GetChangeToken() => inner.GetChangeToken();

    public void Dispose()
    {
        foreach (var source in
            new[] { inner }
                .OfType<IDisposable>()
        )
            source.Dispose();
    }

    private static IReadOnlyList<Endpoint> EndpointsWithReadablePaths(
        EndpointDataSource source,
        IServiceProvider services
    )
    {
        try
        {
            return EndpointsWithSoundFunctions(source, services);
        }
        catch (RoutePatternException exception)
        {
            throw new InvalidOperationException(
                $"The route {exception.Pattern} cannot be built. {exception.Message}",
                exception
            );
        }
    }

    private static IReadOnlyList<Endpoint> EndpointsWithSoundFunctions(
        EndpointDataSource source,
        IServiceProvider services
    )
    {
        try
        {
            return source.Endpoints;
        }
        catch
        {
            source.GetGroupedEndpoints(
                new RouteGroupContext
                {
                    Prefix = RoutePatternFactory.Parse(""),
                    Conventions = [endpoint => RefuseBrokenFunction(endpoint, services)],
                    ApplicationServices = services
                }
            );
            throw;
        }
    }

    private static void RefuseBrokenFunction(EndpointBuilder endpoint, IServiceProvider services)
    {
        try
        {
            foreach (var function in endpoint.Metadata.OfType<MethodInfo>())
                RequestDelegateFactory.Create(
                    function,
                    context => context,
                    new RequestDelegateFactoryOptions
                    {
                        ServiceProvider = services,
                        DisableInferBodyFromParameters =
                            new BodilessHttpMethods(Methods(endpoint))
                                .Any()
                    }
                );
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"The route {MethodsAndPath(endpoint)} cannot be built. {exception.Message}",
                exception
            );
        }
    }

    private static string MethodsAndPath(EndpointBuilder endpoint) =>
        string.Join(
            " ",
            Methods(endpoint)
                .Concat(
                    new[] { endpoint }
                        .OfType<RouteEndpointBuilder>()
                        .Select(route => $"{route.RoutePattern.RawText}")
                )
        );

    private static IEnumerable<string> Methods(EndpointBuilder endpoint) =>
        endpoint.Metadata
            .OfType<IHttpMethodMetadata>()
            .SelectMany(metadata => metadata.HttpMethods);
}
