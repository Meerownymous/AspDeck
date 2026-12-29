using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Route;

/// <summary>
/// All routes of an app.
/// </summary>
// It throws as it is configured if ASP.NET cannot build the full path of a route, or if an app has a second one.
// It throws too if a route takes a User and is open for everyone, or if a route answers the same path as a login.
public sealed class Routes(params IRoute[] routes) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "routes",
        nameof(Routes),
        new AsIngredient(
            builder =>
            {
                AddUser(builder.Services);
                new JoinedRoute(routes)
                    .Configure(builder);
            },
            Place.Routes,
            app =>
            {
                new UserLoginVerifyingRoute(
                    new JoinedRoute(
                        [
                            .. app.Services.GetKeyedServices<IRoute>(typeof(Routes)),
                            .. routes
                        ]
                    )
                ).Map(app);
                VerifyPaths(app);
            }
        )
    )
)
{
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

    private static void VerifyPaths(IEndpointRouteBuilder endpoints)
    {
        try
        {
            RefusePathOfLogin(
                endpoints.DataSources
                    .SelectMany(source => source.Endpoints)
                    .OfType<RouteEndpoint>()
                    .ToArray()
            );
        }
        catch (RoutePatternException exception)
        {
            throw new InvalidOperationException(
                $"The route {exception.Pattern} cannot be built. {exception.Message}",
                exception
            );
        }
    }

    private sealed record Call(string Method, string Path, int Order);

    private static void RefusePathOfLogin(RouteEndpoint[] endpoints)
    {
        var loginCalls =
            endpoints
                .Where(endpoint =>
                    endpoint.Metadata
                        .OfType<ClosedSchemes>()
                        .Any()
                ).SelectMany(Calls)
                .ToHashSet();
        foreach (
            var call in
            endpoints
                .SelectMany(Calls)
                .Where(loginCalls.Contains)
                .GroupBy(call => call)
                .Where(calls => calls.Count() > 1)
                .Select(calls => calls.Key)
        )
            throw new InvalidOperationException(
                $"The route {call.Method} {call.Path} belongs to a login, and another route has the same path. "
                + "Name another path for one of them."
            );
    }

    private static IEnumerable<Call> Calls(RouteEndpoint endpoint) =>
        endpoint.Metadata
            .OfType<IHttpMethodMetadata>()
            .Where(_ => IsForEveryHost(endpoint.Metadata))
            .SelectMany(metadata => metadata.HttpMethods)
            .Select(method =>
                new Call(
                    method,
                    $"/{endpoint.RoutePattern.RawText}"
                        .Replace("//", "/")
                        .TrimEnd('/')
                        .ToLowerInvariant(),
                    endpoint.Order
                )
            );

    private static bool IsForEveryHost(IEnumerable<object> metadata) =>
        metadata
            .OfType<IHostMetadata>()
            .All(host => host.Hosts.Count == 0);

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
