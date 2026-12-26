using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Route;

/// <summary>
/// Routes for the people an access allows.
/// </summary>
// A route with several around it needs each of them to allow the person.
// An [Authorize] on a route still asks for a login.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        AddAccess(
            group,
            access,
            endpoints.ServiceProvider
                .GetRequiredService<IOptions<AuthorizationOptions>>()
                .Value
                .DefaultPolicy
        );
        new JoinedRoute(routes)
            .Map(group);
    }
)
{
    private static void AddAccess(IEndpointConventionBuilder group, IAccess access, AuthorizationPolicy loginPolicy) =>
        // It runs behind all other settings of a route, so it sees each policy and [Authorize].
        group.Finally(endpoint =>
            endpoint.Metadata.Add(
                endpoint.Metadata
                    .OfType<AuthorizationPolicy>()
                    .Any()
                        // That policy names its login, and a second one could change the status of a refusal.
                        ? AccessPolicy(access, [])
                        : PolicyWithLogin(
                            AccessPolicy(access, loginPolicy.AuthenticationSchemes),
                            endpoint.Metadata,
                            loginPolicy
                        )
            )
        );

    private static AuthorizationPolicy PolicyWithLogin(
        AuthorizationPolicy accessPolicy,
        IEnumerable<object> metadata,
        AuthorizationPolicy loginPolicy
    ) =>
        // ASP.NET forgets the login an [Authorize] asks for, once the route has a policy.
        metadata
            .OfType<IAuthorizeData>()
            .Any()
                ? AuthorizationPolicy.Combine(loginPolicy, accessPolicy)
                : accessPolicy;

    private static AuthorizationPolicy AccessPolicy(IAccess access, IEnumerable<string> schemes) =>
        new AuthorizationPolicyBuilder([.. schemes])
            .RequireAssertion(context => access.Allows(context.User))
            .Build();
}
