using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Routes for callers of the given login alone, or a whole app if it has no routes.
/// </summary>
// An Open inside decides by itself who may use its routes.
// Several for the whole app each let their own callers in.
public sealed class Closed(ILogin login, params IRoute[] routes) : IngredientEnvelope(
    new JoinedIngredient(
        login.Ingredient(),
        new AsIngredient(builder => builder.Services.AddAuthorization()),
        routes.Length == 0
            ? new AsIngredient(builder => CloseApp(builder.Services, login))
            : new JoinedIngredient(
                // An Open outside finds here which logins cover no route of its own.
                new AsIngredient(builder => builder.Services.AddSingleton(login)),
                new Routes(
                    new ClosedRoute(
                        login,
                        new JoinedRoute(routes)
                    )
                )
            )
    )
)
{
    private static void CloseApp(IServiceCollection services, ILogin login) =>
        services
            .AddOptions<AuthorizationOptions>()
            // It runs behind the settings of the app, so a stricter policy of the app stays in every order.
            .PostConfigure<IOptions<AuthenticationOptions>>((options, authentication) =>
                CloseRoutes(options, authentication.Value, login)
            );

    private static void CloseRoutes(AuthorizationOptions options, AuthenticationOptions authentication, ILogin login)
    {
        var policy =
            new AuthorizationPolicyBuilder(
                [
                    .. DefaultSchemes(authentication),
                    // The last scheme decides the status, and a login by cookie would answer with a redirect.
                    .. login.Schemes()
                ]
            ).RequireAuthenticatedUser()
                .Build();
        options.DefaultPolicy = AuthorizationPolicy.Combine(options.DefaultPolicy, policy);
        // ASP.NET has null here for an app without a policy of its own.
#pragma warning disable STRICT1016
        options.FallbackPolicy =
            options.FallbackPolicy == null
                ? policy
                : AuthorizationPolicy.Combine(options.FallbackPolicy, policy);
#pragma warning restore STRICT1016
    }

    private static IEnumerable<string> DefaultSchemes(AuthenticationOptions options)
    {
        string?[] candidates = [options.DefaultAuthenticateScheme, options.DefaultScheme];
        return
            candidates
                .OfType<string>()
                .Take(1);
    }

    private sealed class ClosedRoute(ILogin login, IRoute inner) : RouteEnvelope(
        endpoints =>
        {
            var group =
                endpoints
                    .MapGroup("")
                    // An Open inside reads it to ask for the same login.
                    .WithMetadata(login);
            CloseUnopened(group, login);
            inner.Map(group);
        }
    )
    {
        private static void CloseUnopened(IEndpointConventionBuilder group, ILogin login) =>
            // It runs behind each Open inside.
            group.Finally(endpoint =>
            {
                if (IsOpened(endpoint.Metadata) is false)
                    endpoint.Metadata.Add(
                        login.Policy()
                    );
            });

        private static bool IsOpened(IEnumerable<object> metadata) =>
            metadata
                .OfType<IAccess>()
                .Any();
    }
}
