using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace AspDeck.Http;

/// <summary>
/// Filters that ASP.NET uses to validate the parameters of a function.
/// </summary>
// There are none if no parameter has a rule, or if the endpoint turns validation off.
public sealed class ValidationFilters(MethodInfo function, EndpointBuilder endpoint)
    : IEnumerable<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>
{
    public IEnumerator<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>
        GetEnumerator()
    {
        var filters = new List<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>>();
        if (
            function.GetParameters()
                .Any(HasRules)
        )
            AddFilters(filters);
        return filters.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private bool HasRules(ParameterInfo parameter) =>
#pragma warning disable ASP0029
        endpoint.ApplicationServices
            .GetRequiredService<IOptions<ValidationOptions>>()
            .Value
            .TryGetValidatableParameterInfo(parameter, out _);
#pragma warning restore ASP0029

    private void AddFilters(
        List<Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate>> filters
    )
    {
        var endpoints = new DetachedEndpointRouteBuilder(endpoint.ApplicationServices);
        endpoints
            .Map("/", _ => Task.CompletedTask)
            .WithMetadata([.. endpoint.Metadata])
            .Finally(copy => filters.AddRange(copy.FilterFactories));
        _ = endpoints.DataSources.Single().Endpoints;
    }

    private sealed class DetachedEndpointRouteBuilder(IServiceProvider services) : IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => services;

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(services);
    }
}
