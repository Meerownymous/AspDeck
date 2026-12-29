using System.Security.Claims;
using System.Text.RegularExpressions;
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
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AspDeck.OpenId;

/// <summary>
/// Login of people at a provider with OpenID Connect, kept by a cookie.
/// </summary>
// It reads the settings Authority, ClientId and Secret.
// The login path leads to the provider and back to the page in returnUrl, if that page is one of the app.
// A POST to the logout path ends the login here and at the provider.
// /login has /logout, and any other path has /logout below it.
// The provider has to know the path /callback below both paths.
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
                        ThrowIfUnusable(loginPath);
                        builder.Services
                            .AddAuthentication()
                            .AddCookie(cookieScheme, options => SetCookieOptions(options, cookieScheme))
                            .AddOpenIdConnect(
                                providerScheme,
                                options => SetProviderOptions(options, cookieScheme, loginPath, client)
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
                    ),
                    new Post(LogoutPath(loginPath), (HttpContext request, string returnUrl = "/") =>
                        LogOut(
                            request,
                            cookieScheme,
                            providerScheme,
                            LocalUrl(returnUrl)
                        )
                    )
                )
            )
        )
    );

    private static string CookieScheme(string loginPath) =>
        $"{nameof(OpenIdLogin)} {loginPath.TrimEnd('/').ToLowerInvariant()}";

    private static void ThrowIfUnusable(string loginPath)
    {
        if (loginPath.StartsWith('/') is false || loginPath.Length == 1 || loginPath.Contains('{'))
            throw new InvalidOperationException(
                $"The path {loginPath} of the {nameof(OpenIdLogin)} has to begin with a / and to hold no value in braces."
            );
    }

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
