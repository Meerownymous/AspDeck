using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Login with a client id and a secret by Basic authentication, that closes every route to others.
/// </summary>
// It reads the settings ClientId and Secret, and throws as it is configured if one is missing or empty.
// An app may have several, and each lets its own client in.
public sealed class BasicLogin(ISettings settings) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        builder.Services
            .AddSingleton(
                KnownClient(
                    FilledValue(settings, "ClientId"),
                    FilledValue(settings, "Secret")
                )
            ).AddAuthentication(SCHEME);
        builder.Services
            .Configure<AuthenticationOptions>(AddScheme)
            .AddAuthorization(options =>
                options.FallbackPolicy =
                    new AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .Build()
            );
    })
)
{
    private const string SCHEME = "Basic";

    private static void AddScheme(AuthenticationOptions options)
    {
        if (options.Schemes.All(scheme => scheme.Name != SCHEME))
            options.AddScheme(SCHEME, scheme => scheme.HandlerType = typeof(BasicAuthentication));
    }

    private static string FilledValue(ISettings settings, string name)
    {
        var text = settings.Value(name);
        return
            text.Length > 0
                ? text
                : throw new InvalidOperationException($"The setting \"{name}\" of the BasicLogin is empty.");
    }

    private static Client KnownClient(string id, string secret) =>
        new(
            id,
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{id}:{secret}")
            )
        );

    private sealed record Client(string Id, byte[] CredentialsHash);

    private sealed class BasicAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IEnumerable<Client> clients
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        private const string PREFIX = $"{SCHEME} ";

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
            Response.Headers.Append("WWW-Authenticate", $"{SCHEME} realm=\"Login\", charset=\"UTF-8\"");
            return Task.CompletedTask;
        }

        private AuthenticateResult LoginResult(string encodedCredentials)
        {
            var credentials = new byte[encodedCredentials.Length];
            return
                Convert.TryFromBase64String(encodedCredentials, credentials, out var length)
                    ? MatchingClients(credentials[..length])
                        .Select(LoggedIn)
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
                    .Where(client => CryptographicOperations.FixedTimeEquals(client.CredentialsHash, hash))
                    .ToArray();
        }

        private AuthenticateResult LoggedIn(Client client) =>
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [
                                new Claim(ClaimTypes.NameIdentifier, client.Id),
                                new Claim(ClaimTypes.Name, client.Id)
                            ],
                            SCHEME
                        )
                    ),
                    SCHEME
                )
            );
    }
}
