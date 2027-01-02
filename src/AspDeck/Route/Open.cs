using AspDeck.Access;
using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Routes for the callers that an access allows.
/// </summary>
// If a route has several around it, all of them must allow the caller. Inside a Closed, callers use the login of that
// Closed. An [Authorize] on a route still asks for the same things as it would without the Open, and outside a Closed an
// [AllowAnonymous] opens the route to everyone. The app doesn't start if the access needs a login and the route has none to
// ask for. It also doesn't start if a login or a policy isn't ready yet at that point.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
    {
        var group =
            endpoints
                .MapGroup("")
                .WithMetadata(new DistinctAccess(access));
        AddAccess(group, access, endpoints.ServiceProvider);
        new LoginVerifyingRoute(
            access,
            new JoinedRoute(routes)
        ).Map(group);
    }
)
{
    private static void AddAccess(IEndpointConventionBuilder group, IAccess access, IServiceProvider services) =>
        group.Finally(endpoint =>
        {
            var needsLogin = access.NeedsLogin() || HasRuleWithLogin(endpoint.Metadata);
            if (AllowsAnonymous(endpoint.Metadata) is false)
                AddPolicies(
                    endpoint,
                    access,
                    needsLogin,
                    DefaultPolicy(services)
                );
            endpoint.Metadata.Add(new Opened(needsLogin, access.NeedsRole()));
        });

    private static bool HasRuleWithLogin(IList<object> metadata) =>
        metadata
            .OfType<Opened>()
            .Select(opened => opened.NeedsLogin)
            .LastOrDefault(HasOwnRule(metadata));

    private static bool AllowsAnonymous(IEnumerable<object> metadata) =>
        metadata
            .OfType<IAllowAnonymous>()
            .Any();

    private static void AddPolicies(
        EndpointBuilder endpoint,
        IAccess access,
        bool needsLogin,
        AuthorizationPolicy defaultPolicy
    )
    {
        var schemes = AskedSchemes(endpoint.Metadata, defaultPolicy);
        var logins =
            Logins(endpoint.Metadata)
                .ToArray();
        foreach (var policy in
            PoliciesToKeep(endpoint.Metadata, defaultPolicy)
                .ToArray()
        )
            endpoint.Metadata.Add(policy);
        new PolicyMarkingEndpointChange(
            new CallerCheckingEndpointChange(
                schemes,
                async (caller, cancel) =>
                    (access.NeedsLogin() is false || logins.All(login => login.Knows(caller)))
                    && await access.Allows(caller, cancel),
                async (caller, cancel) => needsLogin is false && await access.Allows(caller, cancel)
            )
        ).AddTo(endpoint);
    }

    private static string[] AskedSchemes(IList<object> metadata, AuthorizationPolicy defaultPolicy) =>
        HasPolicy(metadata) || HasAuthorizeData(metadata)
            ? []
            : Logins(metadata)
                .Select(login => login.Schemes())
                .LastOrDefault([.. defaultPolicy.AuthenticationSchemes]);

    private static IEnumerable<ILogin> Logins(IEnumerable<object> metadata) => metadata.OfType<ILogin>();

    private static bool HasOwnRule(IEnumerable<object> metadata) =>
        new AuthorizationMetadata(metadata)
            .Any();

    private static bool HasPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Any();

    private static bool HasAuthorizeData(IEnumerable<object> metadata) =>
        metadata
            .OfType<IAuthorizeData>()
            .Any();

    private static bool AsksForDefaultPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<IAuthorizeData>()
            .Any(data => string.IsNullOrWhiteSpace($"{data.Policy}{data.Roles}"));

    private static IEnumerable<AuthorizationPolicy> PoliciesToKeep(
        IList<object> metadata,
        AuthorizationPolicy defaultPolicy
    ) =>
        Logins(metadata)
            .Any()
                ? ClosedLoginPolicies(metadata)
                : ForgottenDefaultPolicy(metadata, defaultPolicy);

    private static AuthorizationPolicy[] ForgottenDefaultPolicy(
        IList<object> metadata,
        AuthorizationPolicy defaultPolicy
    ) =>
        !HasPolicy(metadata) && AsksForDefaultPolicy(metadata) ? [defaultPolicy] : [];

    private static IEnumerable<AuthorizationPolicy> ClosedLoginPolicies(IList<object> metadata) =>
        HasOwnRule(metadata) is false || metadata
            .OfType<Opened>()
            .Any()
                ? []
                : Logins(metadata)
                    .Select(login =>
                        new AuthorizationPolicy(
                            [new AssertionRequirement(context => login.Knows(context.User))],
                            login.Schemes()
                        )
                    );

    private static AuthorizationPolicy DefaultPolicy(IServiceProvider services) =>
        new ReadyResults<AuthorizationPolicy>(
            services
                .GetRequiredService<IAuthorizationPolicyProvider>()
                .GetDefaultPolicyAsync()
        ).Single();

    private sealed class LoginVerifyingRoute(IAccess access, IRoute inner) : RouteEnvelope(
        endpoints =>
        {
            var group = endpoints.MapGroup("");
            if (access.NeedsLogin())
                VerifyLogins(group, endpoints.ServiceProvider);
            inner.Map(group);
        }
    )
    {
        private static bool HasAppLogin(IServiceProvider services) =>
            DefaultPolicy(services).AuthenticationSchemes.Count > 0
            || services
                .GetServices<IAuthenticationSchemeProvider>()
                .SelectMany(schemes =>
                    new ReadyResults<AuthenticationScheme?>(schemes.GetDefaultAuthenticateSchemeAsync())
                ).OfType<AuthenticationScheme>()
                .ExceptBy(
                    ClosedNames(services),
                    scheme => scheme.Name
                ).Any();

        private static IEnumerable<string> ClosedNames(IServiceProvider services) =>
            services
                .GetServices<ClosedSchemes>()
                .SelectMany(schemes => schemes.Names);

        private static void VerifyLogins(IEndpointConventionBuilder group, IServiceProvider services) =>
            group.Finally(endpoint =>
            {
                if (
                    AllowsAnonymous(endpoint.Metadata) is false
                    && HasOwnLogin(
                        endpoint.Metadata,
                        services.GetRequiredService<IAuthorizationPolicyProvider>()
                    ) is false
                    && HasAppLogin(services) is false
                )
                    throw new InvalidOperationException(
                        $"The route {endpoint.DisplayName} needs a login, and no login covers it. "
                        + "Put a Closed with a login around it, name a default among several, "
                        + "or let NeedsLogin of the access answer false."
                    );
            });

        private static bool HasOwnLogin(IEnumerable<object> metadata, IAuthorizationPolicyProvider policies) =>
            metadata
                .OfType<ILogin>()
                .Any()
            || metadata
                .OfType<AuthorizationPolicy>()
                .Concat(NamedPolicies(metadata, policies))
                .Any(policy => policy.AuthenticationSchemes.Count > 0);

        private static IEnumerable<AuthorizationPolicy> NamedPolicies(
            IEnumerable<object> metadata,
            IAuthorizationPolicyProvider policies
        ) =>
            metadata
                .OfType<IAuthorizeData>()
                .SelectMany(data =>
                    new ReadyResults<AuthorizationPolicy?>(AuthorizationPolicy.CombineAsync(policies, [data]))
                ).OfType<AuthorizationPolicy>();
    }
}
