using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Login;

/// <summary>
/// Login for one client with Basic authentication.
/// </summary>
// It reads the settings ClientId and Secret. The app doesn't start if one of them is missing or empty, or if the id
// contains a colon. Two BasicAuthLogins with the same client id have the same user.
public sealed class BasicAuthLogin(ISettings settings) : LoginEnvelope(
    new SchemeLogin($"{nameof(BasicAuthLogin)} {Guid.NewGuid()}", settings)
)
{
    private sealed class SchemeLogin(string scheme, ISettings settings) : LoginEnvelope(
        new MarkReadingLogin(
            scheme,
            new AsRoute(builder =>
                builder.Services
                    .AddSingleton(
                        KnownClient(
                            scheme,
                            new NonEmptySettings(nameof(BasicAuthLogin), settings)
                        )
                    ).AddSingleton(new HttpAuthenticationScheme(scheme, "basic"))
                    .Configure<AuthenticationOptions>(options =>
                        options.AddScheme(scheme, added => added.HandlerType = typeof(BasicAuthentication))
                    ).AddAuthentication()
            )
        )
    );

    private sealed record Client(string Scheme, string Id, byte[] CredentialsHash);

    private static string VerifiedId(string id) =>
        id.Contains(':')
            ? throw new InvalidOperationException("The setting \"ClientId\" of the BasicAuthLogin has a colon.")
            : id;

    private static Client KnownClient(string scheme, ISettings settings) =>
        ClientWithHash(
            scheme,
            VerifiedId(
                settings.Value("ClientId")
            ),
            settings.Value("Secret")
        );

    private static Client ClientWithHash(string scheme, string id, string secret) =>
        new(
            scheme,
            id,
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{id}:{secret}")
            )
        );

    private sealed class BasicAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IEnumerable<Client> clients
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        private const string PREFIX = "Basic ";

        private const string ISSUER_IN_STORED_IDS = "AspDeck.BasicAuth";

        private const string CHALLENGE = $"{PREFIX}realm=\"Login\", charset=\"UTF-8\"";

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var header = Request.Headers.Authorization.ToString();
            return
                header.StartsWith(PREFIX, StringComparison.OrdinalIgnoreCase)
                    ? await LoginResult(header[PREFIX.Length..])
                    : AuthenticateResult.NoResult();
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            if (Response.Headers.WWWAuthenticate.Contains(CHALLENGE) is false)
                Response.Headers.Append("WWW-Authenticate", CHALLENGE);
            return Task.CompletedTask;
        }

        private async Task<AuthenticateResult> LoginResult(string encodedCredentials)
        {
            var credentials = new byte[encodedCredentials.Length];
            return
                Convert.TryFromBase64String(encodedCredentials, credentials, out var length)
                    ? await ClientResult(
                        SHA256.HashData(credentials[..length])
                    )
                    : AuthenticateResult.Fail("The credentials are no Base64.");
        }

        private async Task<AuthenticateResult> ClientResult(byte[] credentialsHash)
        {
            var ownClients =
                MatchingClients(
                    clients.Where(client => client.Scheme == Scheme.Name),
                    credentialsHash
                );
            return
                ownClients.Length > 0
                    ? SuccessfulLogin(ownClients[0])
                    : await RouteKnowsAny(
                        MatchingClients(clients, credentialsHash)
                    )
                        ? AuthenticateResult.NoResult()
                        : AuthenticateResult.Fail("The client id or the secret is wrong.");
        }

        private async Task<bool> RouteKnowsAny(Client[] matchingClients) =>
            matchingClients.Length > 0
            && await new RouteSchemes(Context)
                .AnyAsync(scheme => matchingClients.Any(client => client.Scheme == scheme));

        private static Client[] MatchingClients(IEnumerable<Client> candidates, byte[] credentialsHash) =>
            candidates
                .Where(client => CryptographicOperations.FixedTimeEquals(client.CredentialsHash, credentialsHash))
                .ToArray();

        private AuthenticateResult SuccessfulLogin(Client client) =>
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [
                                new Claim(
                                    ClaimTypes.NameIdentifier,
                                    client.Id,
                                    ClaimValueTypes.String,
                                    ISSUER_IN_STORED_IDS
                                ),
                                new Claim(ClaimTypes.Name, client.Id)
                            ],
                            Scheme.Name
                        ) { BootstrapContext = new LoginMark(Scheme.Name) }
                    ),
                    Scheme.Name
                )
            );
    }
}
