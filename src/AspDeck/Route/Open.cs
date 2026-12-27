using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Routes for the callers an access allows.
/// </summary>
// A route with several around it needs each of them to allow the caller.
// An [Authorize] on a route asks for the same as without it, and an [AllowAnonymous] opens the route for everyone.
// In an app without a login it throws as it is mapped if the access turns down a caller without one.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        if (LacksLogin(endpoints.ServiceProvider) && TurnsDownAnonymous(access))
            RefuseRoutes(group);
        AddAccess(
            group,
            access,
            endpoints.ServiceProvider
                .GetRequiredService<IAuthorizationPolicyProvider>()
                .GetDefaultPolicyAsync()
                // A route is added without a Task to wait for.
                .GetAwaiter()
                .GetResult()
        );
        new JoinedRoute(routes)
            .Map(group);
    }
)
{
    private static bool LacksLogin(IServiceProvider services) =>
        services
            .GetServices<IAuthenticationSchemeProvider>()
            .All(schemes =>
                schemes
                    .GetAllSchemesAsync()
                    .GetAwaiter()
                    .GetResult()
                    .Any() is false
            );

    private static bool TurnsDownAnonymous(IAccess access) =>
        access
            // ASP.NET gives a request without a login the same empty identity.
            .Allows(new ClaimsPrincipal(new ClaimsIdentity()))
            .GetAwaiter()
            .GetResult() is false;

    private static void RefuseRoutes(IEndpointConventionBuilder group) =>
        // The full path of a route is known once its groups are complete.
        group.Finally(endpoint =>
            throw new InvalidOperationException(
                $"The route {endpoint.DisplayName} turns down a caller without a login, and the app has no login. "
                + "Add one, or open the route for everyone."
            )
        );

    private static void AddAccess(IEndpointConventionBuilder group, IAccess access, AuthorizationPolicy defaultPolicy) =>
        // It runs behind all other settings of a route, so it sees each policy and [Authorize].
        group.Finally(endpoint =>
            endpoint.Metadata.Add(
                HasOwnRule(endpoint.Metadata)
                    // The login of the app would let in callers the rule of the route keeps out.
                    ? AuthorizationPolicy.Combine(
                        [
                            .. ForgottenPolicies(endpoint.Metadata, defaultPolicy),
                            AccessPolicy(access, [])
                        ]
                    )
                    : AccessPolicy(access, defaultPolicy.AuthenticationSchemes)
            )
        );

    private static bool HasOwnRule(IEnumerable<object> metadata) =>
        HasPolicy(metadata)
        || metadata
            .OfType<IAuthorizeData>()
            .Any();

    private static bool HasPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Any();

    private static bool AsksForDefaultPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<IAuthorizeData>()
            .Any(data => string.IsNullOrWhiteSpace($"{data.Policy}{data.Roles}"));

    // ASP.NET forgets the default policy an [Authorize] asks for, once the route has a policy.
    private static AuthorizationPolicy[] ForgottenPolicies(
        IEnumerable<object> metadata,
        AuthorizationPolicy defaultPolicy
    ) =>
        !HasPolicy(metadata) && AsksForDefaultPolicy(metadata) ? [defaultPolicy] : [];

    private static AuthorizationPolicy AccessPolicy(IAccess access, IEnumerable<string> schemes) =>
        new AuthorizationPolicyBuilder([.. schemes])
            .RequireAssertion(context => access.Allows(context.User))
            .Build();
}
