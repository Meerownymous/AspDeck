using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Login;

/// <summary>
/// Identities of a request by the logins its route asks for.
/// </summary>
// Without such a login, that of the whole app counts. The last login comes first, as in ASP.NET.
public sealed class RequestIdentities(HttpContext request) : IAsyncEnumerable<ClaimsIdentity>
{
    public async IAsyncEnumerator<ClaimsIdentity> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var askedSchemes = await RouteSchemes(request);
        var logins = new List<AuthenticateResult>();
        foreach (var scheme in askedSchemes.Length > 0 ? askedSchemes : await AppSchemes(request.RequestServices))
            logins.Insert(
                0,
                await request.AuthenticateAsync(scheme)
            );
        foreach (
            var identity in
            logins
                .Select(login => login.Principal)
                .OfType<ClaimsPrincipal>()
                .DefaultIfEmpty(askedSchemes.Length > 0 ? new ClaimsPrincipal() : request.User)
                .SelectMany(login => login.Identities)
        )
            yield return identity;
    }

    private static async Task<string[]> RouteSchemes(HttpContext request)
    {
        var metadata =
            new[] { request.GetEndpoint() }
                .OfType<Endpoint>()
                .Select(route => route.Metadata)
                .FirstOrDefault(EndpointMetadataCollection.Empty);
        return
            new[]
            {
                await AuthorizationPolicy.CombineAsync(
                    request.RequestServices.GetRequiredService<IAuthorizationPolicyProvider>(),
                    metadata.GetOrderedMetadata<IAuthorizeData>(),
                    metadata.GetOrderedMetadata<AuthorizationPolicy>()
                )
            }.OfType<AuthorizationPolicy>()
                .SelectMany(rule => rule.AuthenticationSchemes)
                .ToArray();
    }

    private static async Task<string[]> AppSchemes(IServiceProvider services) =>
        (
            await Task.WhenAll(
                services
                    .GetServices<IAuthenticationSchemeProvider>()
                    .Select(schemes => schemes.GetDefaultAuthenticateSchemeAsync())
            )
        ).OfType<AuthenticationScheme>()
            .Select(scheme => scheme.Name)
            .ToArray();
}
