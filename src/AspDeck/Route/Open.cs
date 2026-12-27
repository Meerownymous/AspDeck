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
// An app does not start if the access refuses callers without a login and the route has none to ask for.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        AddAccess(
            group,
            access,
            // A route is added without a Task to wait for. The thread pool keeps the wait from blocking its own work.
            Task.Run(
                endpoints.ServiceProvider
                    .GetRequiredService<IAuthorizationPolicyProvider>()
                    .GetDefaultPolicyAsync
            ).GetAwaiter()
                .GetResult()
        );
        new LoginVerifyingRoute(
            access,
            new JoinedRoute(routes)
        ).Map(group);
    }
)
{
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
