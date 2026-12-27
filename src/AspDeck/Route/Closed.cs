using System.Text.Encodings.Web;
using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Route;

/// <summary>
/// Routes for callers of the given login alone.
/// </summary>
// An Open inside decides by itself who may use its routes.
// An app does not start with a Closed inside another one, or with an [AllowAnonymous] on a route inside.
public sealed class Closed(ILogin login, params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(
        new AsRoute(builder => AddServices(builder.Services, login)),
        new OnceAddedRoute(login, login.Route()),
        new GuardedRoute(
            login,
            new JoinedRoute(routes)
        )
    )
)
{
    private const string NO_LOGIN = "NoLogin";

    private static void AddServices(IServiceCollection services, ILogin login)
    {
        services.AddAuthorization();
        services.AddAuthentication();
        services
            .AddSingleton(login)
            .AddSingleton<ILogin>(new NoLogin())
            .Configure<AuthenticationOptions>(AddNoLogin)
            // It runs behind the settings of the app and its logins, so it sees each default they name.
            .AddOptions<AuthenticationOptions>()
            .PostConfigure<IEnumerable<ILogin>>(KeepOutOfDefaults);
    }

    private static void AddNoLogin(AuthenticationOptions options)
    {
        if (options.Schemes.All(scheme => scheme.Name != NO_LOGIN))
            options.AddScheme(NO_LOGIN, scheme => scheme.HandlerType = typeof(NoAuthentication));
    }

    // A login that ASP.NET takes as default would let its callers into routes outside.
    private static void KeepOutOfDefaults(AuthenticationOptions options, IEnumerable<ILogin> logins)
    {
        var closedSchemes =
            logins
                .SelectMany(given => given.Schemes())
                .ToArray();
        var fallback = FallbackScheme(options, closedSchemes);
        options.DefaultAuthenticateScheme =
            OuterScheme([options.DefaultAuthenticateScheme, options.DefaultScheme], closedSchemes, fallback);
        options.DefaultChallengeScheme =
            OuterScheme([options.DefaultChallengeScheme, options.DefaultScheme], closedSchemes, fallback);
        options.DefaultForbidScheme =
            OuterScheme(
                [options.DefaultForbidScheme, options.DefaultChallengeScheme, options.DefaultScheme],
                closedSchemes,
                fallback
            );
    }

    // ASP.NET takes the only scheme of an app as default, so the only one outside stays it.
    private static string FallbackScheme(AuthenticationOptions options, string[] closedSchemes)
    {
        var outerSchemes =
            options.Schemes
                .Select(scheme => scheme.Name)
                .Except(closedSchemes)
                .ToArray();
        return outerSchemes.Length == 1 ? outerSchemes[0] : NO_LOGIN;
    }

    private static string OuterScheme(IEnumerable<string?> candidates, string[] closedSchemes, string fallback) =>
        candidates
            .OfType<string>()
            .Take(1)
            .Except(closedSchemes)
            .FirstOrDefault(fallback);

    private sealed class NoLogin() : LoginEnvelope(
        () => new JoinedRoute(),
        () => [NO_LOGIN],
        _ => false
    );

    private sealed class NoAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(
                AuthenticateResult.NoResult()
            );
    }

    // Several Closed may share one login.
    private sealed class OnceAddedRoute(ILogin login, IRoute inner) : RouteEnvelope(
        builder =>
        {
            if (builder.Services.All(service => login.Equals(service.ServiceKey) is false))
            {
                builder.Services.AddKeyedSingleton(login, inner);
                inner.Configure(builder);
            }
        },
        endpoints =>
        {
            if (
                endpoints.ServiceProvider
                    .GetRequiredKeyedService<IRoute>(login)
                    .Equals(inner)
            )
                inner.Map(endpoints);
        }
    );

    private sealed class GuardedRoute(ILogin login, IRoute inner) : RouteEnvelope(
        inner.Configure,
        endpoints =>
        {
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
                if (IsOpened(endpoint.Metadata) is false)
                    endpoint.Metadata.Add(
                        login.Policy()
                    );
            });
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
                .OfType<IAccess>()
                .Any();
    }
}
