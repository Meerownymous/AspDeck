using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Login;

/// <summary>
/// Names in ASP.NET of the logins that the route of a request asks for.
/// </summary>
public sealed class RouteSchemes(HttpContext request) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var metadata =
            new[] { request.GetEndpoint() }
                .OfType<Endpoint>()
                .Select(route => route.Metadata)
                .FirstOrDefault(EndpointMetadataCollection.Empty);
        foreach (
            var rule in
            new[]
            {
                await AuthorizationPolicy.CombineAsync(
                    request.RequestServices.GetRequiredService<IAuthorizationPolicyProvider>(),
                    metadata.GetOrderedMetadata<IAuthorizeData>(),
                    metadata.GetOrderedMetadata<AuthorizationPolicy>()
                )
            }.OfType<AuthorizationPolicy>()
        )
            foreach (var scheme in rule.AuthenticationSchemes)
                yield return scheme;
    }
}
