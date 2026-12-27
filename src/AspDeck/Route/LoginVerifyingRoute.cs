using System.Security.Claims;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Route that keeps an app from starting if its access needs a login the route lacks.
/// </summary>
// An access needs a login if it refuses a caller without one.
public sealed class LoginVerifyingRoute(IAccess access, IRoute inner) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        if (HasAppLogin(endpoints.ServiceProvider) is false)
            VerifyOwnLogins(
                group,
                access,
                endpoints.ServiceProvider
                    .GetRequiredService<IAuthorizationPolicyProvider>()
            );
        inner.Map(group);
    }
)
{
    private static bool HasAppLogin(IServiceProvider services) =>
        Finished(
            services
                .GetRequiredService<IAuthorizationPolicyProvider>()
                .GetDefaultPolicyAsync
        ).AuthenticationSchemes.Count > 0
        || services
            .GetServices<IAuthenticationSchemeProvider>()
            .Select(schemes => Finished(schemes.GetDefaultAuthenticateSchemeAsync))
            .OfType<AuthenticationScheme>()
            // ASP.NET takes the only scheme as default, also that of a BasicAuth around other routes.
            // A BasicAuth for the whole app stands in the default policy.
            .Any(scheme => scheme.Name != nameof(BasicAuth));

    private static bool RefusesCallerWithoutLogin(IAccess access) =>
        // ASP.NET gives a request without a login the same empty identity.
        Finished(() =>
            access.Allows(
                new ClaimsPrincipal(new ClaimsIdentity())
            )
        ) is false;

    private static void VerifyOwnLogins(
        IEndpointConventionBuilder group,
        IAccess access,
        IAuthorizationPolicyProvider policies
    ) =>
        // The path and the rules of a route are complete once its groups are.
        group.Finally(endpoint =>
        {
            if (
                IsForEveryone(endpoint.Metadata) is false
                && HasOwnLogin(endpoint.Metadata, policies) is false
                // An access may throw for a caller without a login, so it is asked last.
                && RefusesCallerWithoutLogin(access)
            )
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} refuses callers without a login, and no login covers it. "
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
                Finished(() => AuthorizationPolicy.CombineAsync(policies, [data]))
            ).OfType<AuthorizationPolicy>();

    // A route is added without a Task to wait for. The thread pool keeps the wait from blocking its own work.
    private static T Finished<T>(Func<Task<T>> work) =>
        Task.Run(work)
            .GetAwaiter()
            .GetResult();
}
