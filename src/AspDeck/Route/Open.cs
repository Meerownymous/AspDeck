using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Routes for the people an access allows.
/// </summary>
// A route with several around it needs each of them to allow the person.
// An [Authorize] on a route asks for the same as without it, and an [AllowAnonymous] opens the route for everyone.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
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
    private static void AddAccess(IEndpointConventionBuilder group, IAccess access, AuthorizationPolicy defaultPolicy) =>
        // It runs behind all other settings of a route, so it sees each policy and [Authorize].
        group.Finally(endpoint =>
            endpoint.Metadata.Add(
                NamesOwnPolicy(endpoint.Metadata)
                    // The login of the app would let in people the policy of the route keeps out.
                    ? AccessPolicy(access, [])
                    : DefaultingPolicy(access, endpoint.Metadata, defaultPolicy)
            )
        );

    private static bool NamesOwnPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Any()
        || metadata
            .OfType<IAuthorizeData>()
            .Any(data => $"{data.Policy}{data.Roles}".Length > 0);

    private static AuthorizationPolicy DefaultingPolicy(
        IAccess access,
        IEnumerable<object> metadata,
        AuthorizationPolicy defaultPolicy
    ) =>
        metadata
            .OfType<IAuthorizeData>()
            .Any()
                // ASP.NET forgets the default policy of an [Authorize] once the route has another one.
                ? AuthorizationPolicy.Combine(
                    defaultPolicy,
                    AccessPolicy(access, [])
                )
                : AccessPolicy(access, defaultPolicy.AuthenticationSchemes);

    private static AuthorizationPolicy AccessPolicy(IAccess access, IEnumerable<string> schemes) =>
        new AuthorizationPolicyBuilder([.. schemes])
            .RequireAssertion(context => access.Allows(context.User))
            .Build();
}
