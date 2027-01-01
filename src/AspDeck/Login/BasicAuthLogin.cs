using System.Text;
using AspDeck.Setting;
using Microsoft.AspNetCore.Authentication;
using OneOf;

namespace AspDeck.Login;

/// <summary>
/// Login for one client with Basic authentication.
/// </summary>
// It reads the settings ClientId and Secret. The app doesn't start if one of them is missing or empty, or if the id
// contains a colon. Two BasicAuthLogins with the same client id have the same user.
public sealed class BasicAuthLogin(ISettings settings) : LoginEnvelope(
    new AuthorizationHeaderLogin(
        $"{nameof(BasicAuthLogin)} {Guid.NewGuid()}",
        new AuthorizationHeaderLogin.HttpScheme(
            "Basic",
            "Basic realm=\"Login\", charset=\"UTF-8\"",
            "The client id or the secret is wrong."
        ),
        DecodedCredentials,
        () =>
            KnownClient(
                new NonEmptySettings(nameof(BasicAuthLogin), settings)
            )
    )
)
{
    private const string ISSUER_IN_STORED_IDS = "AspDeck.BasicAuth";

    private static AuthorizationHeaderLogin.Client KnownClient(ISettings settings)
    {
        var id =
            VerifiedId(
                settings.Value("ClientId")
            );
        return
            new AuthorizationHeaderLogin.Client(
                id,
                ISSUER_IN_STORED_IDS,
                Encoding.UTF8.GetBytes($"{id}:{settings.Value("Secret")}")
            );
    }

    private static string VerifiedId(string id) =>
        id.Contains(':')
            ? throw new InvalidOperationException("The setting \"ClientId\" of the BasicAuthLogin has a colon.")
            : id;

    private static OneOf<byte[], AuthenticateResult> DecodedCredentials(string base64)
    {
        var credentials = new byte[base64.Length];
        return
            Convert.TryFromBase64String(base64, credentials, out var length)
                ? credentials[..length]
                : AuthenticateResult.Fail("The credentials are no Base64.");
    }
}
