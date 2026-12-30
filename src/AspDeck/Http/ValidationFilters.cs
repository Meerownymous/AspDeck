using System.Collections;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Http;

/// <summary>
/// Filters by which ASP.NET validates the parameters of an endpoint.
/// </summary>
// None without AddValidation, or if the endpoint turns the validation off.
public sealed class ValidationFilters(EndpointBuilder endpoint)
    : IEnumerable<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>
{
    public IEnumerator<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>
        GetEnumerator()
    {
        var filters = new List<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>();
        var endpoints = new DetachedEndpointRouteBuilder(endpoint.ApplicationServices);
        endpoints
            .Map("/", _ => Task.CompletedTask)
            .WithMetadata([.. endpoint.Metadata])
            .Finally(copy => filters.AddRange(copy.FilterFactories));
        _ = endpoints.DataSources.Single().Endpoints;
        return filters.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class DetachedEndpointRouteBuilder(IServiceProvider services) : IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => services;

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(services);
    }
}
