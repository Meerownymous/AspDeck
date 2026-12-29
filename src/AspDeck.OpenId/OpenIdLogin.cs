using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Login of people at a provider with OpenID Connect, kept by a cookie.
/// </summary>
// It reads the settings Authority, ClientId and Secret.
// The login path leads to the provider and back to the page in returnUrl, if that page is one of the app.
// The provider has to know the path /callback below the login path.
// The app does not start if a setting is missing or empty, or if the authority of another machine lacks HTTPS.
public sealed class OpenIdLogin(string loginPath, ISettings settings) : LoginEnvelope(
    new SchemesLogin(
        CookieScheme(loginPath),
        $"{CookieScheme(loginPath)} provider",
        loginPath,
        new NonEmptySettings(nameof(OpenIdLogin), settings)
    )
)
{
    /// <summary>
    /// Login at the path /login.
    /// </summary>
    public OpenIdLogin(ISettings settings) : this("/login", settings)
    { }

    private sealed class SchemesLogin(
        string cookieScheme,
        string providerScheme,
        string loginPath,
        ISettings settings
    ) : LoginEnvelope(
        new MarkReadingLogin(
            cookieScheme,
            new JoinedRoute(
                new AsRoute(builder =>
                    {
                        var client = ProviderClient(settings);
                        var callbackPath = CallbackPathOrThrow(loginPath);
                        builder.Services
                            .AddAuthentication()
                            .AddCookie(cookieScheme, options => SetCookieOptions(options, cookieScheme))
                            .AddOpenIdConnect(
                                providerScheme,
                                options => SetProviderOptions(options, cookieScheme, callbackPath, client)
                            );
                    }
                ),
                new Open(
                    new EveryoneAccess(),
                    new Get(loginPath, (string returnUrl = "/") =>
                        Results.Challenge(
                            new AuthenticationProperties { RedirectUri = LocalUrl(returnUrl) },
                            [providerScheme]
                        )
                    )
                )
            )
        )
    );

    private static string CookieScheme(string loginPath) =>
        $"{nameof(OpenIdLogin)} {loginPath.TrimEnd('/').ToLowerInvariant()}";

    private static string CallbackPathOrThrow(string loginPath) =>
        loginPath.StartsWith('/') && loginPath.Length > 1 && loginPath.Contains('{') is false
            ? $"{loginPath.TrimEnd('/')}/callback"
            : throw new InvalidOperationException(
                $"The path {loginPath} of the {nameof(OpenIdLogin)} has to begin with a / and to hold no value in braces."
            );

    private sealed record Client(Uri Authority, string Id, string Secret);

    private static Client ProviderClient(ISettings settings) =>
        new(
            AuthorityOrThrow(
                settings.Value("Authority")
            ),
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

    private static string LocalUrl(string url) => url.StartsWith('/') && RedirectHttpResult.IsLocalUrl(url) ? url : "/";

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
        string callbackPath,
        Client client
    )
    {
        options.SignInScheme = cookieScheme;
        options.Authority = client.Authority.ToString();
        options.RequireHttpsMetadata = client.Authority.IsLoopback is false;
        options.ClientId = client.Id;
        options.ClientSecret = client.Secret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.CallbackPath = callbackPath;
        options.RemoteSignOutPath = new PathString();
        options.SignedOutCallbackPath = new PathString();
        options.Scope.Add("email");
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.RoleClaimType = "roles";
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            return Answer(context.Response, StatusCodes.Status401Unauthorized);
        };
    }
}
