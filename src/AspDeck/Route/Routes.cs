using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// All routes of an app.
/// </summary>
// It throws as it is configured if ASP.NET cannot build the full path of a route, or if an app has a second one.
// It throws too if a route takes a User and is open for everyone.
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "routes",
        nameof(Routes),
        new AsIngredient(
            new JoinedRoute(routes).Configure,
            Place.Routes,
            app =>
            {
                new UserVerifyingRoute(
                    new JoinedRoute(
                        // A login brings routes that stand outside every group and every Open.
                        new JoinedRoute(
                            app.Services
                                .GetKeyedServices<IRoute>(typeof(Routes))
                                .ToArray()
                        ),
                        new JoinedRoute(routes)
                    )
                ).Map(app);
                VerifyPaths(app);
            }
        )
    )
)
{
    private static void VerifyPaths(IEndpointRouteBuilder endpoints)
    {
        try
        {
            // ASP.NET itself joins the paths at the first request, and one bad path then fails every request.
            foreach (var source in endpoints.DataSources)
                _ = source.Endpoints;
        }
        catch (RoutePatternException exception)
        {
            throw new InvalidOperationException(
                $"The route {exception.Pattern} cannot be built. {exception.Message}",
                exception
            );
        }
    }

    private sealed class UserVerifyingRoute(IRoute inner) : RouteEnvelope(
        inner.Configure,
        endpoints =>
        {
            var group = endpoints.MapGroup("");
            RefuseOpenUser(group, endpoints.ServiceProvider);
            inner.Map(group);
        }
    )
    {
        private static void RefuseOpenUser(IEndpointConventionBuilder group, IServiceProvider services) =>
            // It runs behind each Open and Closed inside.
            group.Finally(endpoint =>
            {
                if (TakesUser(endpoint.Metadata) && IsForEveryone(endpoint.Metadata, services))
                    throw new InvalidOperationException(
                        $"The route {endpoint.DisplayName} takes a User and is open for everyone. "
                        + "Put a Closed with a login around it, or leave the User out."
                    );
            });

        private static bool TakesUser(IEnumerable<object> metadata) =>
            metadata
                .OfType<IParameterBindingMetadata>()
                .Any(parameter => parameter.ParameterInfo.ParameterType == typeof(User));

        private static bool IsForEveryone(IList<object> metadata, IServiceProvider services) =>
            metadata
                .OfType<IAllowAnonymous>()
                .Any()
            || metadata
                .OfType<Opened>()
                .Select(opened => opened.NeedsLogin is false)
                // The outermost Open knows of each one inside.
                .LastOrDefault(
                    HasRule(metadata) is false && HasFallbackPolicy(services) is false
                );

        private static bool HasRule(IEnumerable<object> metadata) =>
            metadata
                .OfType<IAuthorizeData>()
                .Any()
            || metadata
                .OfType<AuthorizationPolicy>()
                .Any();

        // ASP.NET asks for this policy on each route without a rule.
        private static bool HasFallbackPolicy(IServiceProvider services) =>
            new[]
                {
                    services
                        .GetRequiredService<IAuthorizationPolicyProvider>()
                        .GetFallbackPolicyAsync()
                        .ReadyResult()
                }.OfType<AuthorizationPolicy>()
                .Any();
    }
}
