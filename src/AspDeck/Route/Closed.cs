using AspDeck.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Route;

/// <summary>
/// Routes that only callers with the given login can use.
/// </summary>
// An Open inside it decides on its own who may use its routes. The app doesn't start if a Closed is inside another one, or
// if ASP.NET would open a route inside it.
public sealed class Closed(ILogin login, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(
        new LoginRoute(login),
        new GuardedRoute(
            login,
            new DynamicEndpointRefusingRoute(
                nameof(Closed),
                new JoinedRoute(routes)
            )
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
                endpoints.ServiceProvider,
                endpoints.ServiceProvider
                    .GetKeyedServices<ILogin>(typeof(Closed))
                    .LastOrDefault(login)
            );
            inner.Map(group);
        }
    )
    {
        private static void Guard(IEndpointConventionBuilder group, IServiceProvider services, ILogin login)
        {
            group.WithMetadata(new DistinctLogin(login));
            group.Finally(endpoint =>
            {
                RefuseLoginInPolicies(services);
                RefuseSecondLogin(endpoint);
                RefuseAllowAnonymous(endpoint);
                if (IsOpened(endpoint.Metadata) is false)
                    new PolicyMarkingEndpointCheck(
                        new CallerEndpointCheck(
                            login.Schemes(),
                            (caller, _) =>
                                Task.FromResult(
                                    login.Knows(caller)
                                ),
                            (_, _) => Task.FromResult(false)
                        )
                    ).AddTo(endpoint);
            });
        }

        private static void RefuseLoginInPolicies(IServiceProvider services)
        {
            var options =
                services
                    .GetRequiredService<IOptions<AuthorizationOptions>>()
                    .Value;
            if (
                new[] { options.DefaultPolicy, options.FallbackPolicy }
                    .OfType<AuthorizationPolicy>()
                    .SelectMany(policy => policy.AuthenticationSchemes)
                    .Intersect(
                        services
                            .GetServices<ClosedSchemes>()
                            .SelectMany(schemes => schemes.Names)
                    ).Any()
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

        private static bool IsOpened(IEnumerable<object> metadata) =>
            metadata
                .OfType<Opened>()
                .Any();
    }
}
