using System.Security.Claims;
using System.Text.RegularExpressions;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Login;
using AspDeck.LoginKey;
using AspDeck.Request;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Login for people through an OpenID Connect provider, remembered in a cookie.
/// </summary>
// It reads the settings Authority, ClientId and Secret. The login path leads to the provider and then back to the page in
// returnUrl. That page has to belong to the app, or to a website in AllowedOrigins that may send cookies. Any other page
// leads to /. A POST to the logout path ends the login here and at the provider. The logout path for /login is /logout, and
// for any other path it is /logout below that path. The provider has to know the path /callback below both the login and
// the logout path. The app doesn't start if a setting is missing or empty, or if the authority is on another machine and
// has no HTTPS.
public sealed class OpenIdLogin : LoginEnvelope
{
    private readonly string loginPath;
    private readonly ISettings settings;
    private readonly IRoute keysRoute;
    private readonly IFeature<OpenIdConnectOptions>[] features;

    /// <summary>
    /// Login at the path /login.
    /// </summary>
    public OpenIdLogin(ISettings settings, params IFeature<OpenIdConnectOptions>[] features) : this(
        "/login",
        settings,
        features
    )
    { }

    /// <summary>
    /// Login at the given path.
    /// </summary>
    public OpenIdLogin(string loginPath, ISettings settings, params IFeature<OpenIdConnectOptions>[] features) : this(
        loginPath,
        settings,
        new JoinedRoute(),
        features
    )
    { }

    /// <summary>
    /// Login at the path /login, with keys for its cookies.
    /// </summary>
    public OpenIdLogin(
        ISettings settings,
        IXmlRepository keys,
        params IFeature<OpenIdConnectOptions>[] features
    ) : this("/login", settings, keys, features)
    { }

    /// <summary>
    /// Login at the given path, with keys for its cookies.
    /// </summary>
    // Another app with the same keys, path, authority and client id can read the cookies too.
    public OpenIdLogin(
        string loginPath,
        ISettings settings,
        IXmlRepository keys,
        params IFeature<OpenIdConnectOptions>[] features
    ) : this(
        loginPath,
        settings,
        new LoginKeysRoute(loginPath, settings, keys),
        features
    )
    { }

    /// <summary>
    /// The given login with more features.
    /// </summary>
    public OpenIdLogin(OpenIdLogin login, params IFeature<OpenIdConnectOptions>[] features) : this(
        login.loginPath,
        login.settings,
        login.keysRoute,
        [.. login.features, .. features]
    )
    { }

    private OpenIdLogin(
        string loginPath,
        ISettings settings,
        IRoute keysRoute,
        IFeature<OpenIdConnectOptions>[] features
    ) : base(
        new SchemesLogin(
            CookieScheme(loginPath),
            ProviderScheme(loginPath),
            loginPath,
            new NonEmptySettings(nameof(OpenIdLogin), settings),
            keysRoute,
            features
        )
    )
    {
        this.loginPath = loginPath;
        this.settings = settings;
        this.keysRoute = keysRoute;
        this.features = features;
    }

    private sealed class SchemesLogin(
        string cookieScheme,
        string providerScheme,
        string loginPath,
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
                        ThrowIfUnusable(loginPath);
                        builder.Services
                            .AddAuthentication()
                            .AddCookie(cookieScheme, options => SetCookieOptions(options, cookieScheme))
                            .AddOpenIdConnect(
                                providerScheme,
                                options => SetProviderOptions(options, cookieScheme, loginPath, client)
                            );
                        builder.Services
                            .AddOptions<OpenIdConnectOptions>(providerScheme)
                            .Configure<IHostEnvironment>(new JoinedFeature<OpenIdConnectOptions>(features).Configure);
                    },
                    endpoints => ThrowIfFeatureFails(endpoints.ServiceProvider, providerScheme)
                ),
                keysRoute,
                new Open(
                    new EveryoneAccess(),
                    new Get(
                        loginPath,
                        (HttpContext request, string returnUrl = "/") =>
                            Results.Challenge(
                                new AuthenticationProperties
                                {
                                    RedirectUri =
                                        PageUrl(
                                            new CookieSendingOrigins(request.RequestServices),
                                            returnUrl
                                        )
                                },
                                [providerScheme]
                            )
                    ),
                    new Post(
                        LogoutPath(loginPath),
                        (HttpContext request, string returnUrl = "/") =>
                            LogOut(
                                request,
                                cookieScheme,
                                providerScheme,
                                PageUrl(
                                    new CookieSendingOrigins(request.RequestServices),
                                    returnUrl
                                )
                            )
                    )
                )
            )
        )
    );

    private sealed class LoginKeysRoute(string loginPath, ISettings settings, IXmlRepository keys) : RouteEnvelope(
        new AsRoute(
            builder =>
            {
                var client = ProviderClient(settings);
                builder.Services
                    .AddKeyedSingleton<IDataProtectionProvider>(
                        CookieScheme(loginPath),
                        (services, _) =>
                            new LoginDataProtectionProvider(
                                keys,
                                $"{client.Authority} {client.Id}",
                                services.GetRequiredService<ILoggerFactory>()
                            )
                    );
                builder.Services
                    .AddOptions<CookieAuthenticationOptions>(CookieScheme(loginPath))
                    .Configure<IServiceProvider>((options, services) =>
                        options.DataProtectionProvider = Protection(services, loginPath)
                    );
                builder.Services
                    .AddOptions<OpenIdConnectOptions>(ProviderScheme(loginPath))
                    .Configure<IServiceProvider>((options, services) =>
                        options.DataProtectionProvider = Protection(services, loginPath)
                    );
            },
            endpoints => LoadKeys(endpoints.ServiceProvider, loginPath)
        )
    )
    {
        private static void LoadKeys(IServiceProvider services, string loginPath)
        {
            try
            {
                Protection(services, loginPath)
                    .CreateProtector(loginPath)
                    .Protect([]);
            }
            catch (Exception exception)
            {
                services
                    .GetRequiredService<ILogger<OpenIdLogin>>()
                    .LogError(exception, "Nobody can log in at {Path}, for its keys cannot be loaded.", loginPath);
            }
        }

        private static IDataProtectionProvider Protection(IServiceProvider services, string loginPath) =>
            services.GetRequiredKeyedService<IDataProtectionProvider>(CookieScheme(loginPath));
    }

    private static string CookieScheme(string loginPath) =>
        $"{nameof(OpenIdLogin)} {loginPath.TrimEnd('/').ToLowerInvariant()}";

    private static string ProviderScheme(string loginPath) => $"{CookieScheme(loginPath)} provider";

    private static void ThrowIfUnusable(string loginPath)
    {
        if (loginPath.StartsWith('/') is false || loginPath.Length == 1 || loginPath.Contains('{'))
            throw new InvalidOperationException(
                $"The path {loginPath} of the {nameof(OpenIdLogin)} has to begin with a / and to hold no value in braces."
            );
    }

    private static void ThrowIfFeatureFails(IServiceProvider services, string providerScheme) =>
        services
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(providerScheme);

    private static string LogoutPath(string loginPath) =>
        new Regex("(/login)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Replace(
                loginPath.TrimEnd('/'),
                "/logout",
                1
            );

    private static async Task LogOut(HttpContext request, string cookieScheme, string providerScheme, string page)
    {
        request.Response.Redirect(page);
        var login = await request.AuthenticateAsync(cookieScheme);
        if (login.Succeeded)
        {
            await request.SignOutAsync(cookieScheme);
            await EndProviderSession(request, providerScheme, page);
        }
    }

    private static async Task EndProviderSession(HttpContext request, string providerScheme, string page)
    {
        try
        {
            await request.SignOutAsync(
                providerScheme,
                new AuthenticationProperties { RedirectUri = page }
            );
        }
        catch (InvalidOperationException exception)
        {
            request.RequestServices
                .GetRequiredService<ILogger<OpenIdLogin>>()
                .LogWarning(exception, "The provider did not end its session at a logout.");
        }
    }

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

    private static string PageUrl(IEnumerable<string> origins, string url) =>
        origins
            .Where(origin => IsPageOf(origin, url))
            .Select(origin => $"{origin}{PathWithQuery(url)}")
            .FirstOrDefault(LocalUrl(url));

    private static bool IsPageOf(string origin, string url) =>
        url.Any(letter => char.IsControl(letter) || letter == '\\') is false
        && Uri.TryCreate(url, UriKind.Absolute, out var page)
        && page.UserInfo.Length == 0
        && OriginParts(page) == OriginParts(new Uri(origin));

    private static (string, string, int) OriginParts(Uri url) => (url.Scheme, url.IdnHost, url.Port);

    private static string PathWithQuery(string url) =>
        new Uri(url)
            .GetComponents(UriComponents.PathAndQuery | UriComponents.Fragment, UriFormat.UriEscaped);

    private static string LocalUrl(string url) =>
        url.StartsWith('/') && RedirectHttpResult.IsLocalUrl(url)
            ? Encoded(url)
            : "/";

    private static string Encoded(string url) =>
        new Uri(url, UriKind.Relative)
            .GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped);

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
        string loginPath,
        Client client
    )
    {
        options.SignInScheme = cookieScheme;
        options.Authority = client.Authority.ToString();
        options.RequireHttpsMetadata = client.Authority.IsLoopback is false;
        options.ClientId = client.Id;
        options.ClientSecret = client.Secret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.CallbackPath = $"{loginPath.TrimEnd('/')}/callback";
        options.RemoteSignOutPath = new PathString();
        options.SignedOutCallbackPath = $"{LogoutPath(loginPath)}/callback";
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
