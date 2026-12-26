using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Login by Basic authentication for the whole app, or for the given routes alone.
/// </summary>
// It reads the settings ClientId and Secret.
// Without routes it closes the whole app.
// The app does not start if one of them is missing or empty, or if the id has a colon.
// Several for the whole app each let their own client in. The given routes let in the client of this login alone.
public sealed class BasicAuth(ISettings settings, params IRoute[] routes) : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(builder =>
            builder.Services
                .Configure<AuthenticationOptions>(AddScheme)
                .AddAuthentication()
        ),
        new AsIngredient(builder => builder.Services.AddAuthorization()),
        routes.Length == 0
            ? new AsIngredient(builder => CloseApp(builder.Services, settings))
            : new Routes(
                new ClosedRoute(
                    settings,
                    new JoinedRoute(routes)
                )
            )
    )
)
{
    private const string SCHEME = nameof(BasicAuth);

    private static void CloseApp(IServiceCollection services, ISettings settings) =>
        services
            .AddSingleton(
                KnownClient(settings)
            ).AddOptions<AuthorizationOptions>()
            // It runs behind the settings of the app, so a stricter policy of the app stays in every order.
            .PostConfigure<IOptions<AuthenticationOptions>>(CloseRoutes);

    private static void CloseRoutes(AuthorizationOptions options, IOptions<AuthenticationOptions> authentication)
    {
        var policy =
            new AuthorizationPolicyBuilder(
                [
                    .. DefaultSchemes(authentication.Value),
                    // The last scheme decides the status, and a login by cookie would answer with a redirect.
                    SCHEME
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

    private static void AddScheme(AuthenticationOptions options)
    {
        if (options.Schemes.All(scheme => scheme.Name != SCHEME))
            options.AddScheme(SCHEME, scheme => scheme.HandlerType = typeof(BasicAuthentication));
    }

    private static string NonEmptyValue(ISettings settings, string name)
    {
        var text = settings.Value(name);
        return
            text.Length > 0
                ? text
                : throw new InvalidOperationException($"The setting \"{name}\" of the BasicAuth is empty.");
    }

    private static string VerifiedId(string id) =>
        // Basic authentication ends the id at the first colon.
        id.Contains(':')
            ? throw new InvalidOperationException("The setting \"ClientId\" of the BasicAuth has a colon.")
            : id;

    private static Client KnownClient(ISettings settings) =>
        ClientWithHash(
            VerifiedId(
                NonEmptyValue(settings, "ClientId")
            ),
            NonEmptyValue(settings, "Secret")
        );

    private static Client ClientWithHash(string id, string secret) =>
        new(
            id,
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{id}:{secret}")
            )
        );

    private sealed record Client(string Id, byte[] CredentialsHash);

    private sealed class ClosedRoute(ISettings settings, IRoute inner) : RouteEnvelope(
        endpoints =>
        {
            var client = KnownClient(settings);
            inner.Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(client)
                    .RequireAuthorization(
                        new AuthorizationPolicyBuilder(SCHEME)
                            // An [Authorize] of the route may let another login of the app join.
                            .RequireAssertion(context => context.User.Identities.Any(identity => IsOf(client, identity)))
                            .Build()
                    )
            );
        }
    )
    {
        // A cookie keeps the claims of a login and loses its BootstrapContext.
        private static bool IsOf(Client client, ClaimsIdentity identity) => client.Equals(identity.BootstrapContext);
    }

    private sealed class BasicAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IEnumerable<Client> appClients
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        private const string PREFIX = "Basic ";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var header = Request.Headers.Authorization.ToString();
            return
                Task.FromResult(
                    header.StartsWith(PREFIX, StringComparison.OrdinalIgnoreCase)
                        ? LoginResult(header[PREFIX.Length..])
                        : AuthenticateResult.NoResult()
                );
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.Headers.Append("WWW-Authenticate", $"{PREFIX}realm=\"Login\", charset=\"UTF-8\"");
            return Task.CompletedTask;
        }

        private AuthenticateResult LoginResult(string encodedCredentials)
        {
            var credentials = new byte[encodedCredentials.Length];
            return
                Convert.TryFromBase64String(encodedCredentials, credentials, out var length)
                    ? MatchingClients(credentials[..length])
                        .Select(SuccessfulLogin)
                        .FirstOrDefault(
                            AuthenticateResult.Fail("The client id or the secret is wrong.")
                        )
                    : AuthenticateResult.Fail("The credentials are no Base64.");
        }

        private Client[] MatchingClients(byte[] credentials)
        {
            // Hashes have one length, so the comparison takes the same time for every wrong secret.
            var hash = SHA256.HashData(credentials);
            return
                AcceptedClients()
                    .Where(client => CryptographicOperations.FixedTimeEquals(client.CredentialsHash, hash))
                    .ToArray();
        }

        private IEnumerable<Client> AcceptedClients()
        {
            var routeClients = RouteClients(Context.GetEndpoint());
            return routeClients.Length > 0 ? routeClients : appClients;
        }

        private static Client[] RouteClients(Endpoint? endpoint) =>
            // ASP.NET has null here for a request no route answers.
#pragma warning disable STRICT1016
            endpoint == null
#pragma warning restore STRICT1016
                ? []
                : endpoint.Metadata
                    .GetOrderedMetadata<Client>()
                    .ToArray();

        private AuthenticateResult SuccessfulLogin(Client client) =>
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [
                                new Claim(ClaimTypes.NameIdentifier, client.Id),
                                new Claim(ClaimTypes.Name, client.Id)
                            ],
                            SCHEME
                        ) { BootstrapContext = client }
                    ),
                    SCHEME
                )
            );
    }
}
