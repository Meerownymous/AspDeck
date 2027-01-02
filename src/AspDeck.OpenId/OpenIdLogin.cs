using System.Security.Claims;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.LoginKey;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Login for people through an OpenID Connect provider, remembered in a cookie.
/// </summary>
// It reads the settings Authority, ClientId and Secret. The Routes need four answers that take this login: LoginAnswer,
// LoginCallbackAnswer, LogoutAnswer and LogoutCallbackAnswer. The provider has to know the paths of both callbacks. The app
// doesn't start if a route or a setting is missing, if a setting is empty, or if the authority is on another machine and
// has no HTTPS.
public sealed class OpenIdLogin : LoginEnvelope
{
    private readonly string name;
    private readonly ISettings settings;
    private readonly IRoute keysRoute;
    private readonly IFeature<OpenIdConnectOptions>[] features;

    /// <summary>
    /// Login without a name.
    /// </summary>
    public OpenIdLogin(ISettings settings, params IFeature<OpenIdConnectOptions>[] features) : this(
        "",
        settings,
        features
    )
    { }

    /// <summary>
    /// Login with the given name.
    /// </summary>
    // Each login of an app needs its own name, which also names its cookie.
    public OpenIdLogin(string name, ISettings settings, params IFeature<OpenIdConnectOptions>[] features) : this(
        name,
        settings,
        new JoinedRoute(),
        features
    )
    { }

    /// <summary>
    /// Login without a name, with keys for its cookies.
    /// </summary>
    public OpenIdLogin(
        ISettings settings,
        IXmlRepository keys,
        params IFeature<OpenIdConnectOptions>[] features
    ) : this("", settings, keys, features)
    { }

    /// <summary>
    /// Login with the given name and with keys for its cookies.
    /// </summary>
    // Another app with the same keys, name, authority and client id can read the cookies too.
    public OpenIdLogin(
        string name,
        ISettings settings,
        IXmlRepository keys,
        params IFeature<OpenIdConnectOptions>[] features
    ) : this(
        name,
        settings,
        new LoginKeysRoute(name, settings, keys),
        features
    )
    { }

    /// <summary>
    /// The given login with more features.
    /// </summary>
    public OpenIdLogin(OpenIdLogin login, params IFeature<OpenIdConnectOptions>[] features) : this(
        login.name,
        login.settings,
        login.keysRoute,
        [.. login.features, .. features]
    )
    { }

    private OpenIdLogin(
        string name,
        ISettings settings,
        IRoute keysRoute,
        IFeature<OpenIdConnectOptions>[] features
    ) : base(
        new SchemesLogin(
            CookieScheme(name),
            ProviderScheme(name),
            name,
            new NonEmptySettings(nameof(OpenIdLogin), settings),
            keysRoute,
            features
        )
    )
    {
        this.name = name;
        this.settings = settings;
        this.keysRoute = keysRoute;
        this.features = features;
    }

    private sealed class SchemesLogin(
        string cookieScheme,
        string providerScheme,
        string name,
        ISettings settings,
        IRoute keysRoute,
        IFeature<OpenIdConnectOptions>[] features
    ) : LoginEnvelope(
        new MarkReadingLogin(
            cookieScheme,
            new JoinedRoute(
                new AsRoute(
                    builder =>
                    {
                        var client = ProviderClient(settings);
                        ThrowIfTaken(builder.Services, cookieScheme);
                        builder.Services
                            .AddKeyedSingleton<string>(cookieScheme, providerScheme)
                            .AddAuthentication()
                            .AddCookie(cookieScheme, options => SetCookieOptions(options, cookieScheme))
                            .AddOpenIdConnect(
                                providerScheme,
                                options => SetProviderOptions(options, cookieScheme, client)
                            );
                        builder.Services
                            .AddOptions<OpenIdConnectOptions>(providerScheme)
                            .Configure<IHostEnvironment>(new JoinedFeature<OpenIdConnectOptions>(features).Configure)
                            .PostConfigure<IServiceProvider, IHostEnvironment>((options, services, environment) =>
                                RoutePaths(cookieScheme, name, services)
                                    .Configure(options, environment)
                            ).ValidateOnStart();
                    },
                    _ => { }
                ),
                keysRoute
            )
        )
    );

    private sealed class LoginKeysRoute(string name, ISettings settings, IXmlRepository keys) : RouteEnvelope(
        new AsRoute(
            builder =>
            {
                var client = ProviderClient(settings);
                builder.Services
                    .AddKeyedSingleton<IDataProtectionProvider>(
                        CookieScheme(name),
                        (services, _) =>
                            new LoginDataProtectionProvider(
                                keys,
                                $"{client.Authority} {client.Id}",
                                services.GetRequiredService<ILoggerFactory>()
                            )
                    );
                builder.Services
                    .AddOptions<CookieAuthenticationOptions>(CookieScheme(name))
                    .Configure<IServiceProvider>((options, services) =>
                        options.DataProtectionProvider = Protection(services, name)
                    );
                builder.Services
                    .AddOptions<OpenIdConnectOptions>(ProviderScheme(name))
                    .Configure<IServiceProvider>((options, services) =>
                        options.DataProtectionProvider = Protection(services, name)
                    );
            },
            endpoints => LoadKeys(endpoints.ServiceProvider, name)
        )
    )
    {
        private static void LoadKeys(IServiceProvider services, string name)
        {
            try
            {
                Protection(services, name)
                    .CreateProtector(name)
                    .Protect([]);
            }
            catch (Exception exception)
            {
                services
                    .GetRequiredService<ILogger<OpenIdLogin>>()
                    .LogError(
                        exception,
                        "Nobody can log in with the {Login}, for its keys cannot be loaded.",
                        CookieScheme(name)
                    );
            }
        }

        private static IDataProtectionProvider Protection(IServiceProvider services, string name) =>
            services.GetRequiredKeyedService<IDataProtectionProvider>(CookieScheme(name));
    }

    private static string CookieScheme(string name) =>
        $"{nameof(OpenIdLogin)} {name.ToLowerInvariant()}".TrimEnd();

    private static string ProviderScheme(string name) => $"{CookieScheme(name)} provider";

    private static void ThrowIfTaken(IServiceCollection services, string scheme)
    {
        if (services.Any(service => scheme.Equals(service.ServiceKey)))
            throw new InvalidOperationException(
                $"Two logins of the app are called {scheme}. Give one of them another name: "
                + $"new {nameof(OpenIdLogin)}(\"staff\", …)."
            );
    }

    private static CallbackPaths RoutePaths(string scheme, string name, IServiceProvider services) =>
        new(
            scheme,
            name,
            new ReadyResults<RouteEndpoint[]>(
                services
                    .GetRequiredKeyedService<TaskCompletionSource<RouteEndpoint[]>>(typeof(RouteCheck))
                    .Task
            ).Single()
        );

    private sealed record Client(Uri Authority, string Id, string Secret);

    private static Client ProviderClient(ISettings settings) =>
        new(
            AuthorityOrThrow(settings.Value("Authority")),
            settings.Value("ClientId"),
            settings.Value("Secret")
        );

    private static Uri AuthorityOrThrow(string authority) =>
        Uri.TryCreate(authority, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttps || IsLocalHttp(url))
            ? url
            : throw new InvalidOperationException(
                $"The setting \"Authority\" of the {nameof(OpenIdLogin)} is no address with https."
            );

    private static bool IsLocalHttp(Uri url) => url.IsLoopback && url.Scheme == Uri.UriSchemeHttp;

    private static void SetCookieOptions(CookieAuthenticationOptions options, string scheme)
    {
        options.Events.OnRedirectToLogin = context => Answer(context.Response, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => Answer(context.Response, StatusCodes.Status403Forbidden);
        options.Events.OnValidatePrincipal = context => MarkIdentities(context, scheme);
    }

    private static Task Answer(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }

    private static Task MarkIdentities(CookieValidatePrincipalContext context, string scheme)
    {
        foreach (
            var identity in
            new[] { context.Principal }
                .OfType<ClaimsPrincipal>()
                .SelectMany(caller => caller.Identities)
        )
            identity.BootstrapContext = new LoginMark(scheme);
        return Task.CompletedTask;
    }

    private static void SetProviderOptions(
        OpenIdConnectOptions options,
        string cookieScheme,
        Client client
    )
    {
        options.SignInScheme = cookieScheme;
        options.Authority = client.Authority.ToString();
        options.RequireHttpsMetadata = client.Authority.IsLoopback is false;
        options.ClientId = client.Id;
        options.ClientSecret = client.Secret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.RemoteSignOutPath = new PathString();
        options.Scope.Add("email");
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = "roles";
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            return Answer(context.Response, StatusCodes.Status401Unauthorized);
        };
        options.Events.OnRedirectToIdentityProviderForSignOut = context =>
        {
            if (string.IsNullOrEmpty(context.ProtocolMessage.IssuerAddress))
                context.HandleResponse();
            return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = context =>
        {
            KeepIdToken(context);
            return Task.CompletedTask;
        };
    }

    private static void KeepIdToken(TokenValidatedContext context)
    {
        foreach (
            var properties in
            new[] { context.Properties }
                .OfType<AuthenticationProperties>()
        )
            properties.StoreTokens(
                new[] { context.TokenEndpointResponse }
                    .OfType<OpenIdConnectMessage>()
                    .Select(response =>
                        new AuthenticationToken { Name = OpenIdConnectParameterNames.IdToken, Value = response.IdToken }
                    )
            );
    }
}

/// <summary>
/// Smarts that set an option of a login through a provider.
/// </summary>
public static partial class OpenIdLoginSmarts
{
    /// <summary>
    /// Login through a provider that reads the roles of a user from the given claim.
    /// </summary>
    public static OpenIdLogin RolesFrom(this OpenIdLogin login, string claim) =>
        new OpenIdLogin(login, new RolesClaim(claim));
}
