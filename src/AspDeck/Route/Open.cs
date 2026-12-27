using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// Routes for the callers an access allows.
/// </summary>
// A route with several around it needs each of them to allow the caller.
// Inside a Closed, callers use the login of that Closed.
// An [Authorize] on a route asks for the same as without it, and outside a Closed an [AllowAnonymous] opens the route for everyone.
// An app does not start if the access needs a login and the route has none to ask for.
// It does not start either if a login or a policy answers later.
public sealed class Open(IAccess access, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        AddAccess(
            group,
            access,
            DefaultPolicy(endpoints.ServiceProvider)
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
        {
            var needsLogin = access.NeedsLogin() || HasRuleWithLogin(endpoint.Metadata);
            if (IsAnonymous(endpoint.Metadata) is false)
                AddPolicies(endpoint, access, needsLogin, defaultPolicy);
            endpoint.Metadata.Add(new Opened(needsLogin));
        });

    private static bool HasRuleWithLogin(IList<object> metadata) =>
        metadata
            .OfType<Opened>()
            .Select(opened => opened.NeedsLogin)
            .LastOrDefault(
                HasOwnRule(metadata)
            );

    // A Closed around it refuses the attribute.
    private static bool IsAnonymous(IEnumerable<object> metadata) =>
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
        // The policies below count as a rule of the route, so the schemes come first.
        var schemes = AskedSchemes(endpoint.Metadata, defaultPolicy);
        var policies =
            PoliciesToKeep(endpoint.Metadata, defaultPolicy)
                .ToArray();
        var logins =
            Logins(endpoint.Metadata)
                .ToArray();
        foreach (var policy in policies)
            endpoint.Metadata.Add(policy);
        new CallerCheck(
            schemes,
            async caller =>
                (access.NeedsLogin() is false || logins.All(login => login.Knows(caller)))
                && await access.Allows(caller),
            async caller => needsLogin is false && await access.Allows(caller)
        ).AddTo(endpoint);
    }

    private static string[] AskedSchemes(IList<object> metadata, AuthorizationPolicy defaultPolicy) =>
        HasOwnRule(metadata)
            // The login of the app would let in callers the rule of the route keeps out.
            ? []
            : Logins(metadata)
                .Select(login => login.Schemes())
                .LastOrDefault([.. defaultPolicy.AuthenticationSchemes]);

    private static IEnumerable<ILogin> Logins(IEnumerable<object> metadata) => metadata.OfType<ILogin>();

    private static bool HasOwnRule(IEnumerable<object> metadata) =>
        new AccessRules(metadata)
            .Any();

    private static bool HasPolicy(IEnumerable<object> metadata) =>
        metadata
            .OfType<AuthorizationPolicy>()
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
                ? PoliciesOfClosed(metadata)
                : ForgottenDefaultPolicy(metadata, defaultPolicy);

    // ASP.NET forgets the default policy an [Authorize] asks for, once the route has a policy.
    private static AuthorizationPolicy[] ForgottenDefaultPolicy(
        IList<object> metadata,
        AuthorizationPolicy defaultPolicy
    ) =>
        !HasPolicy(metadata) && AsksForDefaultPolicy(metadata) ? [defaultPolicy] : [];

    // The rule of the route may name another login, and that of the Closed still counts.
    private static IEnumerable<AuthorizationPolicy> PoliciesOfClosed(IList<object> metadata) =>
        // An Open inside has added them already.
        HasOwnRule(metadata) is false || metadata
            .OfType<Opened>()
            .Any()
                ? []
                : Logins(metadata)
                    .Select(login =>
                        new AuthorizationPolicy(
                            // An [Authorize] of the route may let another login of the app join.
                            [new AssertionRequirement(context => login.Knows(context.User))],
                            login.Schemes()
                        )
                    );

    private static AuthorizationPolicy DefaultPolicy(IServiceProvider services) =>
        ReadyResult(
            services
                .GetRequiredService<IAuthorizationPolicyProvider>()
                .GetDefaultPolicyAsync()
        );

    private static T ReadyResult<T>(Task<T> task) =>
        task.IsCompleted
            // The task is finished, so this waits for nothing.
            ? task
                .GetAwaiter()
                .GetResult()
            : throw new InvalidOperationException(
                "The logins and policies of an app have to be ready as it starts, and one of them answers later. "
                + "Load it before the app starts."
            );

    private sealed class LoginVerifyingRoute(IAccess access, IRoute inner) : RouteEnvelope(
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
            DefaultPolicy(services).AuthenticationSchemes.Count > 0
            || services
                .GetServices<IAuthenticationSchemeProvider>()
                .Select(schemes =>
                    ReadyResult(
                        schemes.GetDefaultAuthenticateSchemeAsync()
                    )
                ).OfType<AuthenticationScheme>()
                // A Closed makes its scheme without a login the default of the routes outside.
                .ExceptBy(
                    ClosedNames(services),
                    scheme => scheme.Name
                ).Any();

        private static IEnumerable<string> ClosedNames(IServiceProvider services) =>
            services
                .GetServices<ClosedSchemes>()
                .SelectMany(schemes => schemes.Names);

        private static void VerifyOwnLogins(IEndpointConventionBuilder group, IAuthorizationPolicyProvider policies) =>
            // The path and the rules of a route are complete once its groups are.
            group.Finally(endpoint =>
            {
                if (IsAnonymous(endpoint.Metadata) is false && HasOwnLogin(endpoint.Metadata, policies) is false)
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
                    ReadyResult(
                        AuthorizationPolicy.CombineAsync(policies, [data])
                    )
                ).OfType<AuthorizationPolicy>();
    }
}
