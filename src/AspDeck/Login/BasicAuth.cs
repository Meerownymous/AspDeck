using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Login;

/// <summary>
/// Login of one client by Basic authentication.
/// </summary>
// It reads the settings ClientId and Secret.
// The app does not start if one of them is missing or empty, or if the id has a colon.
public sealed class BasicAuth(ISettings settings) : LoginEnvelope(
    // A name of its own keeps the clients of two logins apart.
    new NamedLogin($"{nameof(BasicAuth)} {Guid.NewGuid()}", settings)
)
{
    private sealed class NamedLogin(string scheme, ISettings settings) : LoginEnvelope(
        () =>
            new AsIngredient(builder =>
                builder.Services
                    .AddSingleton(
                        KnownClient(scheme, settings)
                    ).Configure<AuthenticationOptions>(options => AddScheme(options, scheme))
                    .AddAuthentication()
            ),
        () => [scheme],
        caller => caller.Identities.Any(identity => IsFrom(scheme, identity))
    );

    // A cookie keeps the claims of a login and loses this mark.
    private sealed record LoginMark(string Scheme);

    private sealed record Client(string Scheme, string Id, byte[] CredentialsHash);

    private static bool IsFrom(string scheme, ClaimsIdentity identity) =>
        new LoginMark(scheme)
            .Equals(identity.BootstrapContext);

    private static void AddScheme(AuthenticationOptions options, string name)
    {
        // Two Closed may share one login.
        if (options.Schemes.All(scheme => scheme.Name != name))
            options.AddScheme(name, scheme => scheme.HandlerType = typeof(BasicAuthentication));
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

    private static Client KnownClient(string scheme, ISettings settings) =>
        ClientWithHash(
            scheme,
            VerifiedId(
                NonEmptyValue(settings, "ClientId")
            ),
            NonEmptyValue(settings, "Secret")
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
        private const string CHALLENGE = PREFIX + "realm=\"Login\", charset=\"UTF-8\"";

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
            // Several of these logins on one route ask once.
            if (Response.Headers.WWWAuthenticate.Contains(CHALLENGE) is false)
                Response.Headers.Append("WWW-Authenticate", CHALLENGE);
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
                clients
                    .Where(client => client.Scheme == Scheme.Name)
                    .Where(client => CryptographicOperations.FixedTimeEquals(client.CredentialsHash, hash))
                    .ToArray();
        }

        private AuthenticateResult SuccessfulLogin(Client client) =>
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [
                                new Claim(ClaimTypes.NameIdentifier, client.Id),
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
