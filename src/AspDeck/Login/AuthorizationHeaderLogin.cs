using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneOf;

namespace AspDeck.Login;

/// <summary>
/// Login for one client that sends its credentials in the Authorization header.
/// </summary>
// The client is read when the app starts. The app doesn't start if another client has the same credentials.
public sealed class AuthorizationHeaderLogin(
    string loginName,
    AuthorizationHeaderLogin.HttpScheme scheme,
    Func<string, OneOf<byte[], AuthenticateResult>> headerAsCredentials,
    Func<AuthorizationHeaderLogin.Client> client
) : LoginEnvelope(
    new MarkReadingLogin(
        loginName,
        new AsRoute(builder =>
            AddLogin(
                builder.Services,
                loginName,
                scheme,
                headerAsCredentials,
                client()
            )
        )
    )
)
{
    /// <summary>
    /// HTTP authentication scheme, with its challenge and the reason that the log gives for wrong credentials.
    /// </summary>
    public sealed record HttpScheme(string Name, string Challenge, string Refusal);

    /// <summary>
    /// Client with its credentials, and the issuer that its user id depends on.
    /// </summary>
    public sealed record Client(string Id, string Issuer, byte[] Credentials);

    private sealed record KnownClient(
        string LoginName,
        HttpScheme Scheme,
        Func<string, OneOf<byte[], AuthenticateResult>> HeaderAsCredentials,
        (string Id, string Issuer) Identity,
        byte[] CredentialsHash
    );

    private static void AddLogin(
        IServiceCollection services,
        string loginName,
        HttpScheme scheme,
        Func<string, OneOf<byte[], AuthenticateResult>> headerAsCredentials,
        Client client
    )
    {
        var known =
            new KnownClient(
                loginName,
                scheme,
                headerAsCredentials,
                (client.Id, client.Issuer),
                SHA256.HashData(client.Credentials)
            );
        RefuseSharedCredentials(services, known);
        services
            .AddSingleton(known)
            .AddSingleton(new HttpAuthenticationScheme(loginName, scheme.Name.ToLowerInvariant()))
            .Configure<AuthenticationOptions>(options =>
                options.AddScheme(loginName, added => added.HandlerType = typeof(HeaderAuthentication))
            ).AddAuthentication();
    }

    private static void RefuseSharedCredentials(IServiceCollection services, KnownClient added)
    {
        foreach (
            var other in
            services
                .Where(service => service.ServiceType == typeof(KnownClient))
                .Select(service => service.ImplementationInstance)
                .OfType<KnownClient>()
                .Where(known =>
                    known.Identity != added.Identity
                    && HasCredentials(known, added.Scheme, added.CredentialsHash)
                )
        )
            throw new InvalidOperationException(
                $"The clients \"{other.Identity.Id}\" and \"{added.Identity.Id}\" have the same credentials. "
                + "Give each one its own."
            );
    }

    private static bool HasCredentials(KnownClient client, HttpScheme scheme, byte[] credentialsHash) =>
        client.Scheme.Name == scheme.Name
        && CryptographicOperations.FixedTimeEquals(client.CredentialsHash, credentialsHash);

    private sealed class HeaderAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IEnumerable<KnownClient> clients
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var own = OwnClient();
            var prefix = $"{own.Scheme.Name} ";
            var header = Request.Headers.Authorization.ToString();
            return
                header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    ? await own
                        .HeaderAsCredentials(header[prefix.Length..])
                        .Match(
                            credentials =>
                                LoginResult(
                                    own,
                                    SHA256.HashData(credentials)
                                ),
                            Task.FromResult
                        )
                    : AuthenticateResult.NoResult();
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            var challenge = OwnClient().Scheme.Challenge;
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            if (Response.Headers.WWWAuthenticate.Contains(challenge) is false)
                Response.Headers.Append("WWW-Authenticate", challenge);
            return Task.CompletedTask;
        }

        private KnownClient OwnClient() => clients.First(client => client.LoginName == Scheme.Name);

        private async Task<AuthenticateResult> LoginResult(KnownClient own, byte[] credentialsHash) =>
            HasCredentials(own, own.Scheme, credentialsHash)
                ? SuccessfulLogin(own)
                : await RouteKnowsAny(
                    clients
                        .Where(client => HasCredentials(client, own.Scheme, credentialsHash))
                        .ToArray()
                )
                    ? AuthenticateResult.NoResult()
                    : AuthenticateResult.Fail(own.Scheme.Refusal);

        private async Task<bool> RouteKnowsAny(KnownClient[] matchingClients) =>
            matchingClients.Length > 0
            && await new RouteSchemes(Context)
                .AnyAsync(scheme => matchingClients.Any(client => client.LoginName == scheme));

        private static AuthenticateResult SuccessfulLogin(KnownClient client) =>
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new ClaimsPrincipal(
                        new ClaimsIdentity(
                            [
                                new Claim(
                                    ClaimTypes.NameIdentifier,
                                    client.Identity.Id,
                                    ClaimValueTypes.String,
                                    client.Identity.Issuer
                                ),
                                new Claim(ClaimTypes.Name, client.Identity.Id)
                            ],
                            client.LoginName
                        ) { BootstrapContext = new LoginMark(client.LoginName) }
                    ),
                    client.LoginName
                )
            );
    }
}
