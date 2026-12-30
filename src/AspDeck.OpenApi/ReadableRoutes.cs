using System.Security.Claims;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.OpenApi;

/// <summary>
/// Routes that the caller of a description may read about.
/// </summary>
// These are the routes of its group that ask for no more than the description itself, and the ones in a Described. A route
// with an additional check is left out, even if the caller would pass it.
public sealed class ReadableRoutes(HttpContext request) : IAsyncEnumerable<ApiDescription>
{
    public async IAsyncEnumerator<ApiDescription> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var fallbackPolicies = await FallbackPolicies();
        var descriptionMetadata = DescriptionMetadata();
        var routes = GroupRoutes(descriptionMetadata);
        var passedChecks =
            new RequiredChecks(descriptionMetadata, fallbackPolicies)
                .ToHashSet();
        var openAccesses =
            await OpenAccesses(routes, cancellationToken)
                .ToHashSetAsync(cancellationToken: cancellationToken);
        foreach (var (route, endpoints) in routes)
            if (
                SeesClosedRoutes(descriptionMetadata)
                || endpoints.All(metadata =>
                    IsNamed(metadata)
                    || new RequiredChecks(metadata, fallbackPolicies)
                        .All(required => passedChecks.Contains(required) || openAccesses.Contains(required.Check))
                )
            )
                yield return route;
    }

    private object[] DescriptionMetadata() =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .SelectMany(endpoint => endpoint.Metadata)
            .ToArray();

    private (ApiDescription Route, object[][] Endpoints)[] GroupRoutes(object[] descriptionMetadata)
    {
        var endpointsByAction =
            request.RequestServices
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(
                    endpoint => endpoint.Metadata.OfType<ActionDescriptor>(),
                    (endpoint, action) => (action.Id, Metadata: endpoint.Metadata.ToArray())
                ).ToLookup(mapped => mapped.Id, mapped => mapped.Metadata);
        return
            Descriptions()
                .Select(route => (Route: route, Endpoints: Endpoints(route.ActionDescriptor, endpointsByAction)))
                .Where(described =>
                    described.Endpoints.Length > 0
                    && described.Endpoints.All(metadata => IsInGroup(metadata, descriptionMetadata))
                ).ToArray();
    }

    private IEnumerable<ApiDescription> Descriptions()
    {
        request.RequestServices.GetRequiredKeyedService<ApiDescriptionGroupCollection>(typeof(ReadableRoutes));
        return
            request.RequestServices
                .GetRequiredService<IApiDescriptionGroupCollectionProvider>()
                .ApiDescriptionGroups
                .Items
                .SelectMany(group => group.Items);
    }

    private static object[][] Endpoints(ActionDescriptor action, ILookup<string, object[]> endpointsByAction) =>
        action.AttributeRouteInfo is { }
            ? [.. endpointsByAction[action.Id]]
            : [[.. action.EndpointMetadata]];

    private static bool IsInGroup(object[] metadata, object[] descriptionMetadata) =>
        descriptionMetadata
            .OfType<GroupMember>()
            .All(metadata.Contains);

    private bool SeesClosedRoutes(object[] descriptionMetadata) =>
        descriptionMetadata
            .OfType<ReaderRule>()
            .Any(rule => rule.SeesClosedRoutes)
        && request.RequestServices
            .GetRequiredService<IHostEnvironment>()
            .IsDevelopment();

    private static bool IsNamed(object[] metadata) =>
        metadata
            .OfType<DescriptionRule>()
            .Any(rule => rule.IsForEachReader);

    private async Task<AuthorizationPolicy[]> FallbackPolicies() =>
        new[]
            {
                await request.RequestServices
                    .GetRequiredService<IAuthorizationPolicyProvider>()
                    .GetFallbackPolicyAsync()
            }.OfType<AuthorizationPolicy>()
            .ToArray();

    private IAsyncEnumerable<object> OpenAccesses(
        (ApiDescription Route, object[][] Endpoints)[] routes,
        CancellationToken cancel
    ) =>
        routes
            .SelectMany(route => route.Endpoints)
            .Where(metadata => IsNamed(metadata) is false)
            .SelectMany(metadata => metadata.OfType<IAccess>())
            .Distinct()
            .Where(access => access.NeedsLogin() is false)
            .ToAsyncEnumerable()
            .Where(async (access, _) => await access.Allows(new ClaimsPrincipal(new ClaimsIdentity()), cancel))
            .Where(async (access, _) => await access.Allows(request.User, cancel));
}
