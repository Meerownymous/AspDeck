using System.Security.Claims;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.OpenApi;

/// <summary>
/// Routes that the caller of a description may read about.
/// </summary>
// Those of its route group that its callers may use, and those in a Described.
// A route it is unsure about is missing.
public sealed class ReadableRoutes(HttpContext request) : IAsyncEnumerable<ApiDescription>
{
    public async IAsyncEnumerator<ApiDescription> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var fallbackPolicies = await FallbackPolicies();
        var description = Metadata();
        var routes = GroupRoutes(description);
        var passed =
            new PassedChecks(description, fallbackPolicies)
                .ToHashSet();
        if (SeesClosedRoutes(description) is false)
            passed.UnionWith(
                await StrangerAccesses(routes, passed, cancellationToken)
                    .ToArrayAsync(cancellationToken)
            );
        foreach (var route in routes)
            if (
                SeesClosedRoutes(description)
                || IsNamed(route)
                || new PassedChecks(
                    Metadata(route),
                    fallbackPolicies
                ).All(passed.Contains)
            )
                yield return route;
    }

    private object[] Metadata() =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .SelectMany(endpoint => endpoint.Metadata)
            .ToArray();

    private static IList<object> Metadata(ApiDescription route) => route.ActionDescriptor.EndpointMetadata;

    private ApiDescription[] GroupRoutes(object[] description) =>
        request.RequestServices
            .GetRequiredService<IApiDescriptionGroupCollectionProvider>()
            .ApiDescriptionGroups
            .Items
            .SelectMany(group => group.Items)
            .Where(route =>
                description
                    .OfType<GroupMember>()
                    .All(group =>
                        Metadata(route)
                            .Contains(group)
                    )
            ).ToArray();

    private bool SeesClosedRoutes(object[] description) =>
        description
            .OfType<ReaderRule>()
            .Any(rule => rule.SeesClosedRoutes)
        && request.RequestServices
            .GetRequiredService<IHostEnvironment>()
            .IsDevelopment();

    private static bool IsNamed(ApiDescription route) =>
        Metadata(route)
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

    private static IAsyncEnumerable<IAccess> StrangerAccesses(
        ApiDescription[] routes,
        HashSet<object> passed,
        CancellationToken cancel
    ) =>
        routes
            .Where(route => IsNamed(route) is false)
            .SelectMany(Metadata)
            .OfType<IAccess>()
            .Distinct()
            .Where(access => passed.Contains(access) is false && access.NeedsLogin() is false)
            .ToAsyncEnumerable()
            .Where(async (access, _) => await access.Allows(new ClaimsPrincipal(new ClaimsIdentity()), cancel));
}
