using System.Text.Encodings.Web;
using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Route;

/// <summary>
/// Login that only applies to the routes in a Closed.
/// </summary>
// If there are several for the same login, the login is only added once. The login's own routes are mapped by the Routes of
// the app, outside of every group.
public sealed class LoginRoute(ILogin login) : RouteEnvelope(
    builder =>
    {
        AddOnce(builder.Services, typeof(NoAuthentication), () => AddDefaults(builder.Services));
        AddOnce(builder.Services, login, () => AddLogin(builder, login));
    },
    _ => { }
)
{
    private const string NO_LOGIN = "NoLogin";

    private static void AddOnce(IServiceCollection services, object key, Action add)
    {
        if (services.All(service => key.Equals(service.ServiceKey) is false))
        {
            services.AddKeyedSingleton<ClosedSchemes>(key, new ClosedSchemes());
            add();
        }
    }

    private static void AddLogin(WebApplicationBuilder builder, ILogin login)
    {
        var route = login.Route();
        var serviceSnapshot = builder.Services.ToHashSet();
        route.Configure(builder);
        var schemes =
            new ClosedSchemes(
                [
                    .. login.Schemes(),
                    .. AddedSchemes(
                        builder.Services.Except(serviceSnapshot)
                    )
                ]
            );
        builder.Services
            .AddSingleton(schemes)
            .AddKeyedSingleton<IRoute>(typeof(Routes), new SchemesNamingRoute(schemes, route));
    }

    private static IEnumerable<string> AddedSchemes(IEnumerable<ServiceDescriptor> addedServices)
    {
        var options = new AuthenticationOptions();
        var services =
            addedServices
                .Where(service => service.ServiceType == typeof(IConfigureOptions<AuthenticationOptions>))
                .ToArray();
        var configurations =
            services
                .Select(service => service.ImplementationInstance)
                .OfType<IConfigureOptions<AuthenticationOptions>>()
                .ToArray();
        foreach (var configuration in configurations)
            configuration.Configure(options);
        if (configurations.Length < services.Length)
            throw new InvalidOperationException(
                "A login of a Closed sets its AuthenticationOptions by a service, so the Closed cannot see its schemes. "
                + "Set them by AddAuthentication."
            );
        return options.Schemes.Select(scheme => scheme.Name);
    }

    private static void AddDefaults(IServiceCollection services)
    {
        services.AddAuthorization();
        services
            .AddSingleton(new ClosedSchemes(NO_LOGIN))
            .Configure<AuthenticationOptions>(options =>
                options.AddScheme(NO_LOGIN, scheme => scheme.HandlerType = typeof(NoAuthentication))
            ).AddAuthentication();
        services
            .AddOptions<AuthenticationOptions>()
            .PostConfigure<IEnumerable<ClosedSchemes>>(KeepOutOfDefaults);
    }

    private static void KeepOutOfDefaults(AuthenticationOptions options, IEnumerable<ClosedSchemes> closed)
    {
        var closedNames =
            closed
                .SelectMany(schemes => schemes.Names)
                .ToArray();
        var fallback = OnlyOuterScheme(options, closedNames);
        options.DefaultAuthenticateScheme =
            OuterScheme(
                new[] { options.DefaultAuthenticateScheme, options.DefaultScheme }
                    .OfType<string>(),
                closedNames,
                fallback
            );
        options.DefaultForbidScheme =
            OuterScheme(
                new[] { options.DefaultForbidScheme, options.DefaultChallengeScheme, options.DefaultScheme }
                    .OfType<string>(),
                closedNames,
                fallback
            );
        options.DefaultChallengeScheme =
            OuterScheme(
                new[] { options.DefaultChallengeScheme, options.DefaultScheme }
                    .OfType<string>(),
                closedNames,
                fallback
            );
        options.DefaultSignInScheme =
            OuterScheme(
                new[] { options.DefaultSignInScheme, options.DefaultScheme }
                    .OfType<string>(),
                closedNames,
                fallback
            );
    }

    private static string OnlyOuterScheme(AuthenticationOptions options, string[] closedNames)
    {
        var outerNames =
            options.Schemes
                .Select(scheme => scheme.Name)
                .Except(closedNames)
                .ToArray();
        return outerNames.Length == 1 ? outerNames[0] : NO_LOGIN;
    }

    private static string OuterScheme(IEnumerable<string> candidates, string[] closedNames, string fallback) =>
        candidates
            .Take(1)
            .Except(closedNames)
            .FirstOrDefault(fallback);

    private sealed class SchemesNamingRoute(ClosedSchemes schemes, IRoute inner) : RouteEnvelope(
        inner.Configure,
        endpoints =>
            inner.Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(schemes, new PathOwner("a login"))
            )
    );

    private sealed class NoAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());
    }
}
