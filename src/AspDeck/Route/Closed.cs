using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Route;

/// <summary>
/// Routes for callers of the given login alone.
/// </summary>
// An Open inside decides by itself who may use its routes.
// An app does not start with a Closed inside another one, or with a route inside that ASP.NET would open.
public sealed class Closed(ILogin login, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(
        new LoginRoute(login),
        new GuardedRoute(
            login,
            new JoinedRoute(routes)
        )
    )
)
{
    private sealed class GuardedRoute(ILogin login, IRoute inner) : RouteEnvelope(
        inner.Configure,
        endpoints =>
        {
            RefuseLoginInPolicies(endpoints.ServiceProvider);
            var group = endpoints.MapGroup("");
            Guard(
                group,
                endpoints.ServiceProvider
                    // A login that stands in for every other one, such as that of a test.
                    .GetKeyedServices<ILogin>(typeof(Closed))
                    .LastOrDefault(login)
            );
            inner.Map(group);
        }
    )
    {
        private static void Guard(IEndpointConventionBuilder group, ILogin login)
        {
            // An Open inside reads it to ask for the same login.
            group.WithMetadata(login);
            // It runs behind each Open inside.
            group.Finally(endpoint =>
            {
                RefuseSecondLogin(endpoint);
                RefuseAllowAnonymous(endpoint);
                RefuseDynamicEndpoint(endpoint);
                if (IsOpened(endpoint.Metadata) is false)
                    new CallerEndpointCheck(
                        login.Schemes(),
                        caller =>
                            Task.FromResult(
                                login.Knows(caller)
                            ),
                        _ => Task.FromResult(false)
                    ).AddTo(endpoint);
            });
        }

        private static void RefuseLoginInPolicies(IServiceProvider services)
        {
            var options =
                services
                    .GetRequiredService<IOptions<AuthorizationOptions>>()
                    .Value;
            var closedNames =
                services
                    .GetServices<ClosedSchemes>()
                    .SelectMany(schemes => schemes.Names);
            // These policies hold for the whole app, and a login in them would let its callers in outside.
            if (
                new[] { options.DefaultPolicy, options.FallbackPolicy }
                    .OfType<AuthorizationPolicy>()
                    .SelectMany(policy => policy.AuthenticationSchemes)
                    .Intersect(closedNames)
                    .Any()
            )
                throw new InvalidOperationException(
                    "The default or the fallback policy of the app names the login of a Closed. "
                    + "Leave the login to the Closed alone."
                );
        }

        private static void RefuseSecondLogin(EndpointBuilder endpoint)
        {
            if (
                endpoint.Metadata
                    .OfType<ILogin>()
                    .Count() > 1
            )
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} is in a Closed inside another one. Keep one of them."
                );
        }

        private static void RefuseAllowAnonymous(EndpointBuilder endpoint)
        {
            if (
                endpoint.Metadata
                    .OfType<IAllowAnonymous>()
                    .Any()
            )
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} is in a Closed and has an [AllowAnonymous]. "
                    + "Put an Open with an EveryoneAccess around it, or remove the attribute."
                );
        }

        private static void RefuseDynamicEndpoint(EndpointBuilder endpoint)
        {
            if (
                endpoint.Metadata
                    .OfType<IDynamicEndpointMetadata>()
                    .Any(metadata => metadata.IsDynamic)
            )
                throw new InvalidOperationException(
                    $"The route {endpoint.DisplayName} is in a Closed and hands its requests to another endpoint, "
                    + "which the Closed cannot guard. Map that endpoint itself."
                );
        }

        private static bool IsOpened(IEnumerable<object> metadata) =>
            metadata
                .OfType<Opened>()
                .Any();
    }
}
