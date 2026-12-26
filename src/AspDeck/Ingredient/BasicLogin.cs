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
/// Login by Basic authentication that closes every route to requests without it.
/// </summary>
// It reads the settings ClientId and Secret.
// It throws as it is configured if one of them is missing or empty, or if the id has a colon.
// An app may have several, and each lets its own client in.
public sealed class BasicLogin(ISettings settings) : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(builder =>
            builder.Services.AddSingleton(
                ClientWithHash(
                    VerifiedId(
                        NonEmptyValue(settings, "ClientId")
                    ),
                    NonEmptyValue(settings, "Secret")
                )
            )
        ),
        new AsIngredient(builder =>
            builder.Services
                .Configure<AuthenticationOptions>(AddScheme)
                .AddAuthentication()
        ),
        new AsIngredient(builder =>
            builder.Services
                .AddAuthorization()
                .AddOptions<AuthorizationOptions>()
                // It runs behind the settings of the app, so a stricter policy of the app stays in every order.
                .PostConfigure<IOptions<AuthenticationOptions>>(CloseRoutes)
        )
    )
)
{
    private const string SCHEME = nameof(BasicLogin);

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
                : throw new InvalidOperationException($"The setting \"{name}\" of the BasicLogin is empty.");
    }

    private static string VerifiedId(string id) =>
        // Basic authentication ends the id at the first colon.
        id.Contains(':')
            ? throw new InvalidOperationException("The setting \"ClientId\" of the BasicLogin has a colon.")
            : id;

    private static Client ClientWithHash(string id, string secret) =>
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
                clients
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
                            SCHEME
                        )
                    ),
                    SCHEME
                )
            );
    }
}
