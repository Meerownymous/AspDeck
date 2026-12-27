using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Route that keeps an app from starting if its access needs a login the route lacks.
/// </summary>
public sealed class LoginVerifyingRoute(IAccess access, IRoute inner) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        if (access.NeedsLogin() && HasAppLogin(endpoints.ServiceProvider) is false)
            VerifyOwnLogins(
                group,
                endpoints.ServiceProvider
                    .GetRequiredService<IAuthorizationPolicyProvider>()
            );
        inner.Map(group);
    }
)
{
    private static bool HasAppLogin(IServiceProvider services) =>
        services
            .GetRequiredService<IAuthorizationPolicyProvider>()
            .GetDefaultPolicyAsync()
            .ReadyResult()
            .AuthenticationSchemes.Count > 0
        || services
            .GetServices<IAuthenticationSchemeProvider>()
            .Select(schemes =>
                schemes
                    .GetDefaultAuthenticateSchemeAsync()
                    .ReadyResult()
            ).OfType<AuthenticationScheme>()
            // ASP.NET takes the only scheme as default, also that of a BasicAuth around other routes.
            // A BasicAuth for the whole app stands in the default policy.
            .Any(scheme => scheme.Name != nameof(BasicAuth));

    private static void VerifyOwnLogins(IEndpointConventionBuilder group, IAuthorizationPolicyProvider policies) =>
        // The path and the rules of a route are complete once its groups are.
        group.Finally(endpoint =>
        {
            if (IsForEveryone(endpoint.Metadata) is false && HasOwnLogin(endpoint.Metadata, policies) is false)
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} needs a login, and no login covers it. "
                    + "Add one for the whole app or around the route, name a default among several, "
                    + "or open the route for everyone."
                );
        });

    private static bool IsForEveryone(IEnumerable<object> metadata) =>
        metadata
            .OfType<IAllowAnonymous>()
            .Any();

    private static bool HasOwnLogin(IEnumerable<object> metadata, IAuthorizationPolicyProvider policies) =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Concat(
                NamedPolicies(metadata, policies)
            ).Any(policy => policy.AuthenticationSchemes.Count > 0);

    private static IEnumerable<AuthorizationPolicy> NamedPolicies(
        IEnumerable<object> metadata,
        IAuthorizationPolicyProvider policies
    ) =>
        metadata
            .OfType<IAuthorizeData>()
            .Select(data =>
                AuthorizationPolicy
                    .CombineAsync(policies, [data])
                    .ReadyResult()
            ).OfType<AuthorizationPolicy>();
}
