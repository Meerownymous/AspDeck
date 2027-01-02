using AspDeck.Http;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Route;

/// <summary>
/// All routes of an app.
/// </summary>
// It throws during configuration if an app has a second Routes. Reading its endpoints throws if ASP.NET can't build one of
// them, or if a route takes a User and is open to everyone.
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "routes",
        nameof(Routes),
        new AsIngredient(builder =>
            {
                builder.Services
                    .AddKeyedSingleton<string>(typeof(Routes), nameof(Routes))
                    .AddKeyedSingleton(typeof(RouteCheck), (_, _) => new CancellationTokenSource())
                    .AddKeyedSingleton(typeof(RouteCheck), (_, _) => new TaskCompletionSource<RouteEndpoint[]>())
                    .AddKeyedSingleton<IRoute>(typeof(RouteMap), (services, _) => AllRoutes(services, routes));
                AddUser(builder.Services);
                new JoinedRoute(routes)
                    .Configure(builder);
            }
        )
    )
)
{
    private static StickyRoute AllRoutes(IServiceProvider services, IRoute[] routes) =>
        new(
            new UserLoginVerifyingRoute(
                new SingleNameRoute(
                    new JoinedRoute(
                        [
                            .. services.GetKeyedServices<IRoute>(typeof(Routes)),
                            .. routes
                        ]
                    )
                )
            ),
            services
                .GetRequiredKeyedService<CancellationTokenSource>(typeof(RouteCheck))
                .Token
        );

    private static void AddUser(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped(request =>
            RequestUser(request.GetRequiredService<IHttpContextAccessor>())
        );
    }

    private static User RequestUser(IHttpContextAccessor accessor) =>
        new[] { accessor.HttpContext }
            .OfType<HttpContext>()
            .SelectMany(request => new LoggedInUsers(request))
            .Take(1)
            .ToArray() is [var user]
                ? user
                : throw new InvalidOperationException(
                    "The request has no user. Its login has to bring a claim NameIdentifier or \"sub\"."
                );

    private sealed class StickyRoute(IRoute inner, CancellationToken complete) : RouteEnvelope(
        endpoints =>
        {
            var sourceSnapshot = endpoints.DataSources.ToArray();
            inner.Map(endpoints);
            foreach (var source in
                endpoints.DataSources
                    .Except(sourceSnapshot)
                    .ToArray()
            )
            {
                endpoints.DataSources.Remove(source);
                endpoints.DataSources.Add(
                    new StickyDataSource(
                        new FaultNamingDataSource(source, endpoints.ServiceProvider),
                        complete
                    )
                );
            }
        }
    );

    private sealed class StickyDataSource(
        EndpointDataSource inner,
        CancellationToken complete
    ) : EndpointDataSource, IDisposable
    {
        private readonly CompositeEndpointDataSource builtOnce = new([inner]);

        public override IReadOnlyList<Endpoint> Endpoints =>
            complete.IsCancellationRequested
                ? builtOnce.Endpoints
                : inner.Endpoints;

        public override IChangeToken GetChangeToken() =>
            complete.IsCancellationRequested
                ? builtOnce.GetChangeToken()
                : new CancellationChangeToken(complete);

        public void Dispose() => builtOnce.Dispose();
    }

    private sealed class UserLoginVerifyingRoute(IRoute inner) : RouteEnvelope(
        endpoints =>
        {
            var group = endpoints.MapGroup("");
            RefuseUserWithoutLogin(group, endpoints.ServiceProvider);
            inner.Map(group);
        }
    )
    {
        private static void RefuseUserWithoutLogin(IEndpointConventionBuilder group, IServiceProvider services) =>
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
                .LastOrDefault(
                    HasRule(metadata, services) is false
                );

        private static bool HasRule(IEnumerable<object> metadata, IServiceProvider services) =>
            new AuthorizationMetadata(metadata)
                .Concat(
                    new ReadyResults<AuthorizationPolicy?>(
                        services
                            .GetRequiredService<IAuthorizationPolicyProvider>()
                            .GetFallbackPolicyAsync()
                    ).OfType<AuthorizationPolicy>()
                ).Any();
    }
}
