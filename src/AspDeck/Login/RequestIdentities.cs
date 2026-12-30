using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Login;

/// <summary>
/// Identities of a request, from the logins that its route asks for.
/// </summary>
// If the route asks for no login, the login of the whole app counts. The last login comes first, as in ASP.NET.
public sealed class RequestIdentities(HttpContext request) : IAsyncEnumerable<ClaimsIdentity>
{
    public async IAsyncEnumerator<ClaimsIdentity> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var askedSchemes =
            await new RouteSchemes(request)
                .ToArrayAsync();
        var logins = new List<AuthenticateResult>();
        foreach (
            var scheme in
            askedSchemes.Length > 0
                ? askedSchemes
                : await new AppSchemes(request.RequestServices)
                    .ToArrayAsync()
        )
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
}
